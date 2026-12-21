using Microsoft.EntityFrameworkCore;
using OtelYonetim.Data.Context;
using OtelYonetim.Entities.DTOs;
using OtelYonetim.Entities.Enums;
using OtelYonetim.Entities.Models;
using OtelYonetim.Services.Helpers;

namespace OtelYonetim.Services.Services;

public class GuestService
{
    private readonly Func<OtelDbContext> _dbFactory;

    public GuestService(Func<OtelDbContext> dbFactory) => _dbFactory = dbFactory;

    public async Task<List<GuestListDto>> GetGuestsAsync(string? search = null)
    {
        await using var db = _dbFactory();
        var guests = await db.Guests
            .Include(g => g.Reservations)
                .ThenInclude(r => r.Payments)
            .OrderBy(g => g.FirstName)
            .ThenBy(g => g.LastName)
            .ToListAsync();

        var result = guests.Select(g =>
        {
            var validRes = g.Reservations.Where(r => r.Status != ReservationStatus.Cancelled && r.Status != ReservationStatus.NoShow).ToList();
            return new GuestListDto
            {
                Id = g.Id,
                FirstName = g.FirstName,
                LastName = g.LastName,
                FullName = g.FullName,
                IdentityNumber = g.IdentityNumber,
                Phone = g.Phone,
                Email = g.Email,
                City = g.City,
                Address = g.Address,
                Nationality = g.Nationality,
                IsVip = g.IsVip,
                TotalStays = validRes.Count,
                TotalSpent = validRes.SelectMany(r => r.Payments).Sum(p => p.PaymentType == PaymentType.Refund ? -p.Amount : p.Amount),
                LastStayDate = validRes.OrderByDescending(r => r.CheckInDate).FirstOrDefault()?.CheckInDate,
                Notes = g.Notes
            };
        }).ToList();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLowerInvariant();
            result = result.Where(g =>
                g.FullName.ToLowerInvariant().Contains(s) ||
                g.IdentityNumber.ToLowerInvariant().Contains(s) ||
                g.Phone.ToLowerInvariant().Contains(s) ||
                g.Email.ToLowerInvariant().Contains(s) ||
                g.City.ToLowerInvariant().Contains(s)).ToList();
        }

        return result;
    }

    public async Task<Guest?> GetByIdAsync(int id)
    {
        await using var db = _dbFactory();
        return await db.Guests.FindAsync(id);
    }

    public async Task<ServiceResult<Guest>> SaveGuestAsync(Guest model)
    {
        if (string.IsNullOrWhiteSpace(model.FirstName) || string.IsNullOrWhiteSpace(model.LastName))
            return ServiceResult<Guest>.Fail("Ad ve Soyad alanları zorunludur.");
        if (!ValidationHelper.IsValidIdentityOrPassport(model.IdentityNumber, model.Nationality))
            return ServiceResult<Guest>.Fail(model.Nationality == "T.C."
                ? "Geçerli bir 11 haneli T.C. Kimlik Numarası (veya yabancı pasaport no) giriniz."
                : "Geçerli bir pasaport numarası giriniz (6-15 karakter, harf/rakam).");
        if (!ValidationHelper.IsValidPhone(model.Phone))
            return ServiceResult<Guest>.Fail("Geçerli bir telefon numarası giriniz (en az 10 rakam).");
        if (!ValidationHelper.IsValidEmail(model.Email))
            return ServiceResult<Guest>.Fail("Geçerli bir e-posta adresi giriniz.");

        try
        {
            await using var db = _dbFactory();
            var dup = await db.Guests.AnyAsync(g => g.IdentityNumber == model.IdentityNumber.Trim() && g.Id != model.Id);
            if (dup)
                return ServiceResult<Guest>.Fail("Bu T.C. Kimlik / Pasaport numarası ile kayıtlı başka bir müşteri bulunmaktadır.");

            if (model.Id == 0)
            {
                model.FirstName = model.FirstName.Trim();
                model.LastName = model.LastName.Trim();
                model.IdentityNumber = model.IdentityNumber.Trim().ToUpperInvariant();
                model.Phone = model.Phone.Trim();
                model.Email = model.Email.Trim();
                model.CreatedAt = DateTime.Now;
                db.Guests.Add(model);
            }
            else
            {
                var entity = await db.Guests.FindAsync(model.Id);
                if (entity == null) return ServiceResult<Guest>.Fail("Müşteri bulunamadı.");
                entity.FirstName = model.FirstName.Trim();
                entity.LastName = model.LastName.Trim();
                entity.IdentityNumber = model.IdentityNumber.Trim().ToUpperInvariant();
                entity.Phone = model.Phone.Trim();
                entity.Email = model.Email.Trim();
                entity.Address = model.Address.Trim();
                entity.City = model.City.Trim();
                entity.Nationality = model.Nationality.Trim();
                entity.BirthDate = model.BirthDate;
                entity.IsVip = model.IsVip;
                entity.Notes = model.Notes.Trim();
                model = entity;
            }

            await LogHelper.AddAsync(db, "Müşteriler", model.Id == 0 ? "Müşteri Eklendi" : "Müşteri Güncellendi", model.FullName);
            await db.SaveChangesAsync();
            return ServiceResult<Guest>.Ok(model, "Müşteri bilgileri kaydedildi.");
        }
        catch (Exception ex)
        {
            FileLogger.Error("Müşteri kayıt hatası", ex);
            return ServiceResult<Guest>.Fail($"Müşteri kaydedilemedi: {ex.Message}");
        }
    }

    public async Task<ServiceResult> DeleteGuestAsync(int id)
    {
        try
        {
            await using var db = _dbFactory();
            var hasRes = await db.Reservations.AnyAsync(r => r.GuestId == id);
            if (hasRes)
                return ServiceResult.Fail("Bu müşteriye ait rezervasyon veya konaklama kaydı bulunduğu için silinemez.");

            var hasInv = await db.Invoices.AnyAsync(i => i.GuestId == id);
            if (hasInv)
                return ServiceResult.Fail("Bu müşteriye ait fatura kaydı bulunduğu için silinemez.");

            var entity = await db.Guests.FindAsync(id);
            if (entity == null) return ServiceResult.Fail("Müşteri bulunamadı.");
            db.Guests.Remove(entity);
            await LogHelper.AddAsync(db, "Müşteriler", "Müşteri Silindi", entity.FullName);
            await db.SaveChangesAsync();
            return ServiceResult.Ok("Müşteri kaydı silindi.");
        }
        catch (Exception ex)
        {
            FileLogger.Error("Müşteri silme hatası", ex);
            return ServiceResult.Fail($"Müşteri silinemedi: {ex.Message}");
        }
    }

    public async Task<List<ReservationListDto>> GetGuestStayHistoryAsync(int guestId)
    {
        await using var db = _dbFactory();
        var list = await db.Reservations
            .Include(r => r.Guest)
            .Include(r => r.Room).ThenInclude(rm => rm!.RoomType)
            .Include(r => r.FolioItems)
            .Include(r => r.Payments)
            .Where(r => r.GuestId == guestId)
            .OrderByDescending(r => r.CheckInDate)
            .ToListAsync();

        return list.Select(r =>
        {
            var charges = r.FolioItems.Sum(f => f.ItemType == FolioItemType.Discount ? -f.TotalAmount : f.TotalAmount);
            var paid = r.Payments.Sum(p => p.PaymentType == PaymentType.Refund ? -p.Amount : p.Amount);
            return new ReservationListDto
            {
                Id = r.Id,
                ReservationCode = r.ReservationCode,
                GuestId = r.GuestId,
                GuestName = r.Guest?.FullName ?? "",
                RoomId = r.RoomId,
                RoomNumber = r.Room?.RoomNumber ?? "",
                RoomTypeName = r.Room?.RoomType?.Name ?? "",
                CheckInDate = r.CheckInDate,
                CheckOutDate = r.CheckOutDate,
                Nights = r.Nights,
                Adults = r.Adults,
                Children = r.Children,
                BoardType = r.BoardType,
                TotalAmount = r.TotalAmount,
                TotalCharges = charges,
                TotalPaid = paid,
                Balance = charges - paid,
                Status = r.Status,
                Notes = r.Notes
            };
        }).ToList();
    }
}
