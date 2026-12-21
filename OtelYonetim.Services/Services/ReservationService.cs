using Microsoft.EntityFrameworkCore;
using OtelYonetim.Data.Context;
using OtelYonetim.Entities.DTOs;
using OtelYonetim.Entities.Enums;
using OtelYonetim.Entities.Models;
using OtelYonetim.Services.Helpers;

namespace OtelYonetim.Services.Services;

public class ReservationService
{
    private readonly Func<OtelDbContext> _dbFactory;

    public ReservationService(Func<OtelDbContext> dbFactory) => _dbFactory = dbFactory;

    public async Task<List<ReservationListDto>> GetReservationsAsync(DateTime? from = null, DateTime? to = null, ReservationStatus? status = null)
    {
        await using var db = _dbFactory();
        var query = db.Reservations
            .Include(r => r.Guest)
            .Include(r => r.Room).ThenInclude(rm => rm!.RoomType)
            .Include(r => r.FolioItems)
            .Include(r => r.Payments)
            .AsQueryable();

        if (from.HasValue)
            query = query.Where(r => r.CheckOutDate.Date >= from.Value.Date);
        if (to.HasValue)
            query = query.Where(r => r.CheckInDate.Date <= to.Value.Date);
        if (status.HasValue)
            query = query.Where(r => r.Status == status.Value);

        var list = await query.OrderByDescending(r => r.CheckInDate).ToListAsync();
        return list.Select(MapToDto).ToList();
    }

    public async Task<Reservation?> GetByIdAsync(int id)
    {
        await using var db = _dbFactory();
        return await db.Reservations
            .Include(r => r.Guest)
            .Include(r => r.Room).ThenInclude(rm => rm!.RoomType)
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task<bool> HasConflictAsync(int roomId, DateTime checkIn, DateTime checkOut, int excludeReservationId = 0)
    {
        await using var db = _dbFactory();
        var s = checkIn.Date;
        var e = checkOut.Date;
        return await db.Reservations.AnyAsync(r =>
            r.Id != excludeReservationId &&
            r.RoomId == roomId &&
            r.Status != ReservationStatus.Cancelled &&
            r.Status != ReservationStatus.NoShow &&
            r.Status != ReservationStatus.CheckedOut &&
            r.CheckInDate.Date < e &&
            r.CheckOutDate.Date > s);
    }

    public async Task<ServiceResult<Reservation>> SaveReservationAsync(Reservation model)
    {
        if (model.GuestId <= 0)
            return ServiceResult<Reservation>.Fail("Lütfen bir müşteri seçiniz.");
        if (model.RoomId <= 0)
            return ServiceResult<Reservation>.Fail("Lütfen bir oda seçiniz.");
        if (model.CheckOutDate.Date <= model.CheckInDate.Date)
            return ServiceResult<Reservation>.Fail("Çıkış tarihi, giriş tarihinden sonra olmalıdır.");
        if (model.Adults <= 0)
            return ServiceResult<Reservation>.Fail("Yetişkin sayısı en az 1 olmalıdır.");
        if (model.Children < 0)
            return ServiceResult<Reservation>.Fail("Çocuk sayısı negatif olamaz.");
        if (model.PrePayment < 0)
            return ServiceResult<Reservation>.Fail("Ön ödeme tutarı negatif olamaz.");

        try
        {
            await using var db = _dbFactory();
            var room = await db.Rooms.FindAsync(model.RoomId);
            if (room == null || !room.IsActive)
                return ServiceResult<Reservation>.Fail("Seçilen oda bulunamadı veya pasif durumda.");
            if (room.Status == RoomStatus.Maintenance && model.Status != ReservationStatus.Cancelled)
                return ServiceResult<Reservation>.Fail($"Oda {room.RoomNumber} bakımda olduğu için rezervasyon yapılamaz.");

            if (model.Adults + model.Children > room.Capacity + 1)
                return ServiceResult<Reservation>.Fail($"Seçilen kişi sayısı oda kapasitesini ({room.Capacity} kişi + en fazla 1 ek yatak) aşıyor.");

            var s = model.CheckInDate.Date;
            var e = model.CheckOutDate.Date;
            var conflict = await db.Reservations.AnyAsync(r =>
                r.Id != model.Id &&
                r.RoomId == model.RoomId &&
                r.Status != ReservationStatus.Cancelled &&
                r.Status != ReservationStatus.NoShow &&
                r.Status != ReservationStatus.CheckedOut &&
                r.CheckInDate.Date < e &&
                r.CheckOutDate.Date > s);

            if (conflict)
                return ServiceResult<Reservation>.Fail($"Oda {room.RoomNumber}, seçilen tarihler ({s:dd.MM.yyyy} - {e:dd.MM.yyyy}) arasında başka bir rezervasyonla çakışıyor.");

            var setting = await db.HotelSettings.FirstOrDefaultAsync();
            var multiplier = setting?.SeasonalMultiplier > 0 ? setting.SeasonalMultiplier : 1.0m;
            var vatRate = setting?.DefaultVatRate ?? 10m;
            var prefix = setting?.ReservationPrefix ?? "RZV";

            var nights = Math.Max(1, (e - s).Days);
            var roomPricePerNight = model.RoomPricePerNight > 0 ? model.RoomPricePerNight : Math.Round(room.NightlyPrice * multiplier, 2);
            var boardPricePerNight = model.BoardType.GetExtraPricePerPerson() * (model.Adults + model.Children * 0.5m);
            var totalAccommodation = (roomPricePerNight + boardPricePerNight) * nights;

            Reservation entity;
            if (model.Id == 0)
            {
                var count = await db.Reservations.CountAsync() + 1;
                string code;
                do
                {
                    code = $"{prefix}-{DateTime.Now.Year}-{count:0000}";
                    count++;
                } while (await db.Reservations.AnyAsync(r => r.ReservationCode == code));

                entity = new Reservation
                {
                    ReservationCode = code,
                    GuestId = model.GuestId,
                    RoomId = model.RoomId,
                    CheckInDate = s,
                    CheckOutDate = e,
                    Adults = model.Adults,
                    Children = model.Children,
                    BoardType = model.BoardType,
                    RoomPricePerNight = roomPricePerNight,
                    BoardPricePerNight = boardPricePerNight,
                    SeasonalMultiplier = multiplier,
                    PrePayment = model.PrePayment,
                    TotalAmount = totalAccommodation,
                    Status = model.Status == 0 ? ReservationStatus.Confirmed : model.Status,
                    Notes = model.Notes?.Trim() ?? "",
                    CreatedByUserId = AppSession.CurrentUser?.Id,
                    CreatedAt = DateTime.Now
                };
                db.Reservations.Add(entity);
                await db.SaveChangesAsync();

                // Konaklama Folio satırı oluştur
                var sub = Math.Round(totalAccommodation / (1 + vatRate / 100m), 2);
                db.FolioItems.Add(new FolioItem
                {
                    ReservationId = entity.Id,
                    ItemType = FolioItemType.Accommodation,
                    Description = $"Oda {room.RoomNumber} Konaklama ({nights} gece, {entity.BoardType.ToTurkish()})",
                    Quantity = nights,
                    UnitPrice = roomPricePerNight + boardPricePerNight,
                    VatRate = vatRate,
                    SubTotal = sub,
                    VatAmount = totalAccommodation - sub,
                    TotalAmount = totalAccommodation,
                    TransactionDate = DateTime.Now,
                    AddedByUserId = AppSession.CurrentUser?.Id
                });

                // Ön ödeme varsa Payment kaydı ekle
                if (entity.PrePayment > 0)
                {
                    db.Payments.Add(new Payment
                    {
                        ReservationId = entity.Id,
                        Amount = entity.PrePayment,
                        Method = PaymentMethod.CreditCard,
                        PaymentType = PaymentType.Deposit,
                        PaymentDate = DateTime.Now,
                        ReferenceNo = $"ON-{entity.ReservationCode}",
                        Description = "Rezervasyon ön ödemesi",
                        ReceivedByUserId = AppSession.CurrentUser?.Id
                    });
                }

                await LogHelper.AddAsync(db, "Rezervasyon", "Yeni Rezervasyon", $"{entity.ReservationCode} - Oda {room.RoomNumber} ({s:dd.MM.yyyy}-{e:dd.MM.yyyy})");
            }
            else
            {
                entity = await db.Reservations
                    .Include(r => r.FolioItems)
                    .FirstOrDefaultAsync(r => r.Id == model.Id) ?? throw new InvalidOperationException("Rezervasyon bulunamadı.");

                if (entity.Status == ReservationStatus.CheckedOut)
                    return ServiceResult<Reservation>.Fail("Çıkışı yapılmış rezervasyon düzenlenemez.");

                entity.GuestId = model.GuestId;
                entity.RoomId = model.RoomId;
                entity.CheckInDate = s;
                entity.CheckOutDate = e;
                entity.Adults = model.Adults;
                entity.Children = model.Children;
                entity.BoardType = model.BoardType;
                entity.RoomPricePerNight = roomPricePerNight;
                entity.BoardPricePerNight = boardPricePerNight;
                entity.PrePayment = model.PrePayment;
                entity.TotalAmount = totalAccommodation;
                entity.Status = model.Status;
                entity.Notes = model.Notes?.Trim() ?? "";
                entity.UpdatedAt = DateTime.Now;

                // Konaklama Folio satırını güncelle
                var accItem = entity.FolioItems.FirstOrDefault(f => f.ItemType == FolioItemType.Accommodation);
                if (accItem != null)
                {
                    var sub = Math.Round(totalAccommodation / (1 + vatRate / 100m), 2);
                    accItem.Description = $"Oda {room.RoomNumber} Konaklama ({nights} gece, {entity.BoardType.ToTurkish()})";
                    accItem.Quantity = nights;
                    accItem.UnitPrice = roomPricePerNight + boardPricePerNight;
                    accItem.VatRate = vatRate;
                    accItem.SubTotal = sub;
                    accItem.VatAmount = totalAccommodation - sub;
                    accItem.TotalAmount = totalAccommodation;
                }

                await LogHelper.AddAsync(db, "Rezervasyon", "Rezervasyon Güncellendi", $"{entity.ReservationCode} - Oda {room.RoomNumber}");
            }

            await db.SaveChangesAsync();
            return ServiceResult<Reservation>.Ok(entity, $"Rezervasyon kaydedildi ({entity.ReservationCode}).");
        }
        catch (Exception ex)
        {
            FileLogger.Error("Rezervasyon kayıt hatası", ex);
            return ServiceResult<Reservation>.Fail($"Rezervasyon kaydedilemedi: {ex.Message}");
        }
    }

    public async Task<ServiceResult> UpdateDatesFromSchedulerAsync(int reservationId, int newRoomId, DateTime newStart, DateTime newEnd)
    {
        try
        {
            var res = await GetByIdAsync(reservationId);
            if (res == null) return ServiceResult.Fail("Rezervasyon bulunamadı.");
            if (res.Status is ReservationStatus.CheckedOut or ReservationStatus.Cancelled or ReservationStatus.NoShow)
                return ServiceResult.Fail("Bu durumdaki rezervasyon zaman çizelgesinde taşınamaz.");

            res.RoomId = newRoomId;
            res.CheckInDate = newStart.Date;
            res.CheckOutDate = newEnd.Date <= newStart.Date ? newStart.Date.AddDays(1) : newEnd.Date;
            res.RoomPricePerNight = 0; // recalculate if room changed
            var r = await SaveReservationAsync(res);
            return r;
        }
        catch (Exception ex)
        {
            FileLogger.Error("Scheduler güncelleme hatası", ex);
            return ServiceResult.Fail($"Güncelleme başarısız: {ex.Message}");
        }
    }

    public async Task<ServiceResult> CancelReservationAsync(int id, bool isNoShow = false)
    {
        try
        {
            await using var db = _dbFactory();
            var entity = await db.Reservations.Include(r => r.Room).FirstOrDefaultAsync(r => r.Id == id);
            if (entity == null) return ServiceResult.Fail("Rezervasyon bulunamadı.");
            if (entity.Status == ReservationStatus.CheckedIn)
                return ServiceResult.Fail("Giriş yapmış rezervasyon iptal edilemez. Önce check-out işlemi yapılmalıdır.");
            if (entity.Status == ReservationStatus.CheckedOut)
                return ServiceResult.Fail("Çıkışı tamamlanmış rezervasyon iptal edilemez.");

            entity.Status = isNoShow ? ReservationStatus.NoShow : ReservationStatus.Cancelled;
            entity.UpdatedAt = DateTime.Now;
            await LogHelper.AddAsync(db, "Rezervasyon", isNoShow ? "No-Show İşaretlendi" : "İptal Edildi", entity.ReservationCode);
            await db.SaveChangesAsync();
            return ServiceResult.Ok(isNoShow ? "Rezervasyon No-Show olarak işaretlendi." : "Rezervasyon iptal edildi.");
        }
        catch (Exception ex)
        {
            FileLogger.Error("Rezervasyon iptal hatası", ex);
            return ServiceResult.Fail($"İşlem başarısız: {ex.Message}");
        }
    }

    public async Task<ServiceResult> DeleteReservationAsync(int id)
    {
        try
        {
            await using var db = _dbFactory();
            var hasPayments = await db.Payments.AnyAsync(p => p.ReservationId == id);
            if (hasPayments)
                return ServiceResult.Fail("Bu rezervasyona bağlı ödeme kayıtları olduğu için silinemez. Bunun yerine 'İptal Et' seçeneğini kullanınız.");

            var hasInvoices = await db.Invoices.AnyAsync(i => i.ReservationId == id);
            if (hasInvoices)
                return ServiceResult.Fail("Bu rezervasyona bağlı fatura bulunduğu için silinemez.");

            var entity = await db.Reservations.FindAsync(id);
            if (entity == null) return ServiceResult.Fail("Rezervasyon bulunamadı.");
            if (entity.Status == ReservationStatus.CheckedIn)
                return ServiceResult.Fail("Aktif konaklaması olan rezervasyon silinemez.");

            db.Reservations.Remove(entity);
            await LogHelper.AddAsync(db, "Rezervasyon", "Rezervasyon Silindi", entity.ReservationCode);
            await db.SaveChangesAsync();
            return ServiceResult.Ok("Rezervasyon silindi.");
        }
        catch (Exception ex)
        {
            FileLogger.Error("Rezervasyon silme hatası", ex);
            return ServiceResult.Fail($"Silme işlemi başarısız: {ex.Message}");
        }
    }

    internal static ReservationListDto MapToDto(Reservation r)
    {
        var charges = r.FolioItems.Sum(f => f.ItemType == FolioItemType.Discount ? -f.TotalAmount : f.TotalAmount);
        var paid = r.Payments.Sum(p => p.PaymentType == PaymentType.Refund ? -p.Amount : p.Amount);
        return new ReservationListDto
        {
            Id = r.Id,
            ReservationCode = r.ReservationCode,
            GuestId = r.GuestId,
            GuestName = r.Guest?.FullName ?? "",
            GuestPhone = r.Guest?.Phone ?? "",
            RoomId = r.RoomId,
            RoomNumber = r.Room?.RoomNumber ?? "",
            RoomTypeName = r.Room?.RoomType?.Name ?? "",
            CheckInDate = r.CheckInDate,
            CheckOutDate = r.CheckOutDate,
            ActualCheckInDate = r.ActualCheckInDate,
            ActualCheckOutDate = r.ActualCheckOutDate,
            Nights = r.Nights,
            Adults = r.Adults,
            Children = r.Children,
            BoardType = r.BoardType,
            RoomPricePerNight = r.RoomPricePerNight,
            BoardPricePerNight = r.BoardPricePerNight,
            PrePayment = r.PrePayment,
            TotalAmount = r.TotalAmount,
            TotalCharges = charges,
            TotalPaid = paid,
            Balance = charges - paid,
            Status = r.Status,
            Notes = r.Notes
        };
    }
}
