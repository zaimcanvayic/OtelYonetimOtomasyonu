using Microsoft.EntityFrameworkCore;
using OtelYonetim.Data.Context;
using OtelYonetim.Entities.DTOs;
using OtelYonetim.Entities.Enums;
using OtelYonetim.Entities.Models;
using OtelYonetim.Services.Helpers;

namespace OtelYonetim.Services.Services;

public class FrontDeskService
{
    private readonly Func<OtelDbContext> _dbFactory;

    public FrontDeskService(Func<OtelDbContext> dbFactory) => _dbFactory = dbFactory;

    public async Task<ServiceResult> CheckInAsync(int reservationId, bool isEarlyCheckIn = false, string? note = null)
    {
        try
        {
            await using var db = _dbFactory();
            var res = await db.Reservations
                .Include(r => r.Room)
                .Include(r => r.Guest)
                .FirstOrDefaultAsync(r => r.Id == reservationId);

            if (res == null) return ServiceResult.Fail("Rezervasyon bulunamadı.");
            if (res.Status == ReservationStatus.CheckedIn)
                return ServiceResult.Fail("Bu rezervasyon için zaten check-in yapılmış.");
            if (res.Status is ReservationStatus.CheckedOut or ReservationStatus.Cancelled or ReservationStatus.NoShow)
                return ServiceResult.Fail($"'{res.Status.ToTurkish()}' durumundaki rezervasyona check-in yapılamaz.");

            var room = res.Room!;
            if (room.Status == RoomStatus.Maintenance)
                return ServiceResult.Fail($"Oda {room.RoomNumber} bakımda olduğu için check-in yapılamaz. Önce oda değiştiriniz.");
            if (room.Status == RoomStatus.Occupied)
                return ServiceResult.Fail($"Oda {room.RoomNumber} şu anda dolu görünüyor. Lütfen kontrol ediniz.");

            res.Status = ReservationStatus.CheckedIn;
            res.ActualCheckInDate = DateTime.Now;
            res.UpdatedAt = DateTime.Now;
            if (!string.IsNullOrWhiteSpace(note))
                res.Notes = string.IsNullOrWhiteSpace(res.Notes) ? note : $"{res.Notes} | {note}";

            room.Status = RoomStatus.Occupied;

            // Close any pending housekeeping tasks for this room
            var openTasks = await db.HousekeepingTasks.Where(t => t.RoomId == room.Id && t.Status != HousekeepingStatus.Ready).ToListAsync();
            foreach (var t in openTasks)
            {
                t.Status = HousekeepingStatus.Ready;
                t.CompletedAt = DateTime.Now;
            }

            if (isEarlyCheckIn)
            {
                var setting = await db.HotelSettings.FirstOrDefaultAsync();
                var pct = setting?.EarlyCheckInFeePercent ?? 25m;
                var vatRate = setting?.DefaultVatRate ?? 10m;
                var fee = Math.Round(res.RoomPricePerNight * (pct / 100m), 2);
                var sub = Math.Round(fee / (1 + vatRate / 100m), 2);
                db.FolioItems.Add(new FolioItem
                {
                    ReservationId = res.Id,
                    ItemType = FolioItemType.EarlyCheckIn,
                    Description = $"Erken Giriş Ücreti (%{pct:N0})",
                    Quantity = 1,
                    UnitPrice = fee,
                    VatRate = vatRate,
                    SubTotal = sub,
                    VatAmount = fee - sub,
                    TotalAmount = fee,
                    TransactionDate = DateTime.Now,
                    AddedByUserId = AppSession.CurrentUser?.Id
                });
            }

            await LogHelper.AddAsync(db, "Check-in / Out", "Check-in Yapıldı", $"{res.ReservationCode} - Oda {room.RoomNumber} ({res.Guest?.FullName})");
            await db.SaveChangesAsync();
            return ServiceResult.Ok($"Oda {room.RoomNumber} için check-in başarıyla tamamlandı.");
        }
        catch (Exception ex)
        {
            FileLogger.Error("Check-in hatası", ex);
            return ServiceResult.Fail($"Check-in yapılamadı: {ex.Message}");
        }
    }

    public async Task<ServiceResult> ChangeRoomAsync(int reservationId, int newRoomId, string? reason = null)
    {
        try
        {
            await using var db = _dbFactory();
            var res = await db.Reservations
                .Include(r => r.Room)
                .Include(r => r.FolioItems)
                .FirstOrDefaultAsync(r => r.Id == reservationId);

            if (res == null) return ServiceResult.Fail("Rezervasyon bulunamadı.");
            if (res.Status != ReservationStatus.CheckedIn && res.Status != ReservationStatus.Confirmed && res.Status != ReservationStatus.Pending)
                return ServiceResult.Fail("Bu durumdaki rezervasyon için oda değiştirilemez.");

            if (res.RoomId == newRoomId)
                return ServiceResult.Fail("Mevcut oda ile yeni oda aynı olamaz.");

            var newRoom = await db.Rooms.FindAsync(newRoomId);
            if (newRoom == null || !newRoom.IsActive)
                return ServiceResult.Fail("Yeni oda bulunamadı.");
            if (newRoom.Status == RoomStatus.Maintenance)
                return ServiceResult.Fail($"Oda {newRoom.RoomNumber} bakımda olduğu için seçilemez.");
            if (newRoom.Status == RoomStatus.Occupied && res.Status == ReservationStatus.CheckedIn)
                return ServiceResult.Fail($"Oda {newRoom.RoomNumber} şu anda dolu.");

            var conflict = await db.Reservations.AnyAsync(r =>
                r.Id != res.Id &&
                r.RoomId == newRoomId &&
                r.Status != ReservationStatus.Cancelled &&
                r.Status != ReservationStatus.NoShow &&
                r.Status != ReservationStatus.CheckedOut &&
                r.CheckInDate.Date < res.CheckOutDate.Date &&
                r.CheckOutDate.Date > res.CheckInDate.Date);

            if (conflict)
                return ServiceResult.Fail($"Oda {newRoom.RoomNumber} bu tarihler arasında başka bir rezervasyonla çakışıyor.");

            var oldRoom = res.Room!;
            var oldRoomNo = oldRoom.RoomNumber;

            if (res.Status == ReservationStatus.CheckedIn)
            {
                oldRoom.Status = RoomStatus.Dirty;
                newRoom.Status = RoomStatus.Occupied;
                db.HousekeepingTasks.Add(new HousekeepingTask
                {
                    RoomId = oldRoom.Id,
                    Status = HousekeepingStatus.Dirty,
                    Priority = TaskPriority.Normal,
                    Notes = $"Oda değişimi ({oldRoomNo} → {newRoom.RoomNumber}) nedeniyle temizlik bekliyor."
                });
            }

            res.RoomId = newRoom.Id;
            res.RoomPricePerNight = newRoom.NightlyPrice;
            res.UpdatedAt = DateTime.Now;
            if (!string.IsNullOrWhiteSpace(reason))
                res.Notes = string.IsNullOrWhiteSpace(res.Notes) ? $"Oda Değişimi: {reason}" : $"{res.Notes} | Oda Değişimi: {reason}";

            // Konaklama tutarını yeni oda fiyatına göre güncelle
            var setting = await db.HotelSettings.FirstOrDefaultAsync();
            var vatRate = setting?.DefaultVatRate ?? 10m;
            var totalAcc = (res.RoomPricePerNight + res.BoardPricePerNight) * res.Nights;
            res.TotalAmount = totalAcc;

            var accItem = res.FolioItems.FirstOrDefault(f => f.ItemType == FolioItemType.Accommodation);
            if (accItem != null)
            {
                var sub = Math.Round(totalAcc / (1 + vatRate / 100m), 2);
                accItem.Description = $"Oda {newRoom.RoomNumber} Konaklama ({res.Nights} gece, {res.BoardType.ToTurkish()}) [Eski: {oldRoomNo}]";
                accItem.UnitPrice = res.RoomPricePerNight + res.BoardPricePerNight;
                accItem.SubTotal = sub;
                accItem.VatAmount = totalAcc - sub;
                accItem.TotalAmount = totalAcc;
            }

            await LogHelper.AddAsync(db, "Check-in / Out", "Oda Değiştirildi", $"{res.ReservationCode}: {oldRoomNo} → {newRoom.RoomNumber}");
            await db.SaveChangesAsync();
            return ServiceResult.Ok($"Oda başarıyla {oldRoomNo} → {newRoom.RoomNumber} olarak değiştirildi.");
        }
        catch (Exception ex)
        {
            FileLogger.Error("Oda değiştirme hatası", ex);
            return ServiceResult.Fail($"Oda değiştirilemedi: {ex.Message}");
        }
    }

    public async Task<ServiceResult<Invoice>> CheckOutAsync(
        int reservationId,
        bool isLateCheckOut,
        decimal discountAmount,
        decimal collectPaymentAmount,
        PaymentMethod paymentMethod,
        string? note = null)
    {
        try
        {
            await using var db = _dbFactory();
            var res = await db.Reservations
                .Include(r => r.Room)
                .Include(r => r.Guest)
                .Include(r => r.FolioItems)
                .Include(r => r.Payments)
                .FirstOrDefaultAsync(r => r.Id == reservationId);

            if (res == null) return ServiceResult<Invoice>.Fail("Rezervasyon bulunamadı.");
            if (res.Status != ReservationStatus.CheckedIn)
                return ServiceResult<Invoice>.Fail("Yalnızca giriş yapılmış (Checked-in) rezervasyonlara check-out yapılabilir.");

            var setting = await db.HotelSettings.FirstOrDefaultAsync();
            var vatRate = setting?.DefaultVatRate ?? 10m;
            var invPrefix = setting?.InvoicePrefix ?? "FTR";

            if (isLateCheckOut)
            {
                var pct = setting?.LateCheckOutFeePercent ?? 30m;
                var fee = Math.Round(res.RoomPricePerNight * (pct / 100m), 2);
                var sub = Math.Round(fee / (1 + vatRate / 100m), 2);
                var item = new FolioItem
                {
                    ReservationId = res.Id,
                    ItemType = FolioItemType.LateCheckOut,
                    Description = $"Geç Çıkış Ücreti (%{pct:N0})",
                    Quantity = 1,
                    UnitPrice = fee,
                    VatRate = vatRate,
                    SubTotal = sub,
                    VatAmount = fee - sub,
                    TotalAmount = fee,
                    TransactionDate = DateTime.Now,
                    AddedByUserId = AppSession.CurrentUser?.Id
                };
                db.FolioItems.Add(item);
                res.FolioItems.Add(item);
            }

            if (discountAmount > 0)
            {
                var dSub = Math.Round(discountAmount / (1 + vatRate / 100m), 2);
                var disc = new FolioItem
                {
                    ReservationId = res.Id,
                    ItemType = FolioItemType.Discount,
                    Description = "Check-out İndirimi",
                    Quantity = 1,
                    UnitPrice = discountAmount,
                    VatRate = vatRate,
                    SubTotal = dSub,
                    VatAmount = discountAmount - dSub,
                    TotalAmount = discountAmount,
                    TransactionDate = DateTime.Now,
                    AddedByUserId = AppSession.CurrentUser?.Id
                };
                db.FolioItems.Add(disc);
                res.FolioItems.Add(disc);
            }

            if (collectPaymentAmount > 0)
            {
                var pay = new Payment
                {
                    ReservationId = res.Id,
                    Amount = collectPaymentAmount,
                    Method = paymentMethod,
                    PaymentType = PaymentType.Checkout,
                    PaymentDate = DateTime.Now,
                    ReferenceNo = $"CO-{res.ReservationCode}",
                    Description = "Check-out hesap kapatma tahsilatı",
                    ReceivedByUserId = AppSession.CurrentUser?.Id
                };
                db.Payments.Add(pay);
                res.Payments.Add(pay);
            }

            var subTotal = res.FolioItems.Sum(f => f.ItemType == FolioItemType.Discount ? -f.SubTotal : f.SubTotal);
            var vatAmount = res.FolioItems.Sum(f => f.ItemType == FolioItemType.Discount ? -f.VatAmount : f.VatAmount);
            var discTotal = res.FolioItems.Where(f => f.ItemType == FolioItemType.Discount).Sum(f => f.TotalAmount);
            var grandTotal = res.FolioItems.Sum(f => f.ItemType == FolioItemType.Discount ? -f.TotalAmount : f.TotalAmount);
            var paidTotal = res.Payments.Sum(p => p.PaymentType == PaymentType.Refund ? -p.Amount : p.Amount);
            var balance = Math.Max(0, grandTotal - paidTotal);

            // Fatura oluştur
            var count = await db.Invoices.CountAsync() + 1;
            string invNo;
            do
            {
                invNo = $"{invPrefix}-{DateTime.Now.Year}-{count:0000}";
                count++;
            } while (await db.Invoices.AnyAsync(i => i.InvoiceNumber == invNo));

            var invoice = new Invoice
            {
                InvoiceNumber = invNo,
                ReservationId = res.Id,
                GuestId = res.GuestId,
                IssueDate = DateTime.Now,
                SubTotal = subTotal,
                VatRate = vatRate,
                VatAmount = vatAmount,
                DiscountAmount = discTotal,
                TotalAmount = grandTotal,
                PaidAmount = paidTotal,
                Balance = balance,
                Notes = note?.Trim() ?? "Teşekkür eder, tekrar bekleriz.",
                IssuedByUserId = AppSession.CurrentUser?.Id
            };
            db.Invoices.Add(invoice);

            // Rezervasyon ve oda durumu güncelle
            res.Status = ReservationStatus.CheckedOut;
            res.ActualCheckOutDate = DateTime.Now;
            res.UpdatedAt = DateTime.Now;

            var room = res.Room!;
            room.Status = RoomStatus.Dirty;

            // Housekeeping görevi oluştur
            db.HousekeepingTasks.Add(new HousekeepingTask
            {
                RoomId = room.Id,
                Status = HousekeepingStatus.Dirty,
                Priority = TaskPriority.High,
                Notes = $"Check-out sonrası temizlik ({res.ReservationCode} - {res.Guest?.FullName}).",
                CreatedAt = DateTime.Now
            });

            await LogHelper.AddAsync(db, "Check-in / Out", "Check-out Yapıldı", $"{res.ReservationCode} - Oda {room.RoomNumber} | Fatura: {invNo} | Toplam: {grandTotal:N2} ₺");
            await db.SaveChangesAsync();
            return ServiceResult<Invoice>.Ok(invoice, $"Check-out tamamlandı. Fatura No: {invNo}. Oda {room.RoomNumber} temizlik listesine aktarıldı.");
        }
        catch (Exception ex)
        {
            FileLogger.Error("Check-out hatası", ex);
            return ServiceResult<Invoice>.Fail($"Check-out yapılamadı: {ex.Message}");
        }
    }
}
