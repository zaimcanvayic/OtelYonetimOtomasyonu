using Microsoft.EntityFrameworkCore;
using OtelYonetim.Data.Context;
using OtelYonetim.Entities.DTOs;
using OtelYonetim.Entities.Enums;
using OtelYonetim.Entities.Models;
using OtelYonetim.Services.Helpers;

namespace OtelYonetim.Services.Services;

public class FolioService
{
    private readonly Func<OtelDbContext> _dbFactory;

    public FolioService(Func<OtelDbContext> dbFactory) => _dbFactory = dbFactory;

    public async Task<List<ServiceDefinition>> GetServiceDefinitionsAsync(bool onlyActive = false)
    {
        await using var db = _dbFactory();
        var q = db.ServiceDefinitions.AsQueryable();
        if (onlyActive) q = q.Where(x => x.IsActive);
        return await q.OrderBy(x => x.Category).ThenBy(x => x.Name).ToListAsync();
    }

    public async Task<ServiceResult<ServiceDefinition>> SaveServiceDefinitionAsync(ServiceDefinition model)
    {
        if (string.IsNullOrWhiteSpace(model.Name))
            return ServiceResult<ServiceDefinition>.Fail("Hizmet adı zorunludur.");
        if (model.UnitPrice <= 0)
            return ServiceResult<ServiceDefinition>.Fail("Birim fiyat sıfırdan büyük olmalıdır.");
        if (model.VatRate < 0 || model.VatRate > 100)
            return ServiceResult<ServiceDefinition>.Fail("KDV oranı 0 ile 100 arasında olmalıdır.");

        try
        {
            await using var db = _dbFactory();
            if (model.Id == 0)
            {
                model.Name = model.Name.Trim();
                db.ServiceDefinitions.Add(model);
            }
            else
            {
                var entity = await db.ServiceDefinitions.FindAsync(model.Id);
                if (entity == null) return ServiceResult<ServiceDefinition>.Fail("Hizmet tanımı bulunamadı.");
                entity.Name = model.Name.Trim();
                entity.Category = model.Category;
                entity.UnitPrice = model.UnitPrice;
                entity.VatRate = model.VatRate;
                entity.Unit = model.Unit.Trim();
                entity.Description = model.Description.Trim();
                entity.IsActive = model.IsActive;
            }

            await LogHelper.AddAsync(db, "Ekstra Hizmetler", model.Id == 0 ? "Hizmet Eklendi" : "Hizmet Güncellendi", model.Name);
            await db.SaveChangesAsync();
            return ServiceResult<ServiceDefinition>.Ok(model, "Hizmet tanımı kaydedildi.");
        }
        catch (Exception ex)
        {
            FileLogger.Error("Hizmet tanımı kayıt hatası", ex);
            return ServiceResult<ServiceDefinition>.Fail($"Hizmet kaydedilemedi: {ex.Message}");
        }
    }

    public async Task<ServiceResult> DeleteServiceDefinitionAsync(int id)
    {
        try
        {
            await using var db = _dbFactory();
            var used = await db.FolioItems.AnyAsync(f => f.ServiceDefinitionId == id);
            if (used)
                return ServiceResult.Fail("Bu hizmet geçmiş folyo kayıtlarında kullanıldığı için silinemez. İsterseniz pasife alabilirsiniz.");

            var entity = await db.ServiceDefinitions.FindAsync(id);
            if (entity == null) return ServiceResult.Fail("Hizmet tanımı bulunamadı.");
            db.ServiceDefinitions.Remove(entity);
            await LogHelper.AddAsync(db, "Ekstra Hizmetler", "Hizmet Silindi", entity.Name);
            await db.SaveChangesAsync();
            return ServiceResult.Ok("Hizmet tanımı silindi.");
        }
        catch (Exception ex)
        {
            FileLogger.Error("Hizmet silme hatası", ex);
            return ServiceResult.Fail($"Hizmet silinemedi: {ex.Message}");
        }
    }

    public async Task<FolioSummaryDto?> GetFolioSummaryAsync(int reservationId)
    {
        await using var db = _dbFactory();
        var res = await db.Reservations
            .Include(r => r.Guest)
            .Include(r => r.Room).ThenInclude(rm => rm!.RoomType)
            .Include(r => r.FolioItems).ThenInclude(f => f.ServiceDefinition)
            .Include(r => r.FolioItems).ThenInclude(f => f.AddedByUser)
            .Include(r => r.Payments).ThenInclude(p => p.ReceivedByUser)
            .FirstOrDefaultAsync(r => r.Id == reservationId);

        if (res == null) return null;

        var items = res.FolioItems
            .OrderByDescending(f => f.TransactionDate)
            .Select(f => new FolioItemDto
            {
                Id = f.Id,
                ReservationId = f.ReservationId,
                ItemType = f.ItemType,
                CategoryName = f.ServiceDefinition?.Category.ToTurkish() ?? f.ItemType.ToTurkish(),
                Description = f.Description,
                Quantity = f.Quantity,
                UnitPrice = f.UnitPrice,
                VatRate = f.VatRate,
                SubTotal = f.SubTotal,
                VatAmount = f.VatAmount,
                TotalAmount = f.TotalAmount,
                TransactionDate = f.TransactionDate,
                AddedByName = f.AddedByUser?.FullName ?? "Sistem"
            }).ToList();

        var payments = res.Payments
            .OrderByDescending(p => p.PaymentDate)
            .Select(p => new PaymentListDto
            {
                Id = p.Id,
                ReservationId = p.ReservationId,
                ReservationCode = res.ReservationCode,
                GuestName = res.Guest?.FullName ?? "",
                RoomNumber = res.Room?.RoomNumber ?? "",
                Amount = p.Amount,
                Method = p.Method,
                PaymentType = p.PaymentType,
                PaymentDate = p.PaymentDate,
                ReferenceNo = p.ReferenceNo,
                Description = p.Description,
                ReceivedByName = p.ReceivedByUser?.FullName ?? "Sistem"
            }).ToList();

        var subTotal = items.Sum(i => i.ItemType == FolioItemType.Discount ? -i.SubTotal : i.SubTotal);
        var vatTotal = items.Sum(i => i.ItemType == FolioItemType.Discount ? -i.VatAmount : i.VatAmount);
        var discount = items.Where(i => i.ItemType == FolioItemType.Discount).Sum(i => i.TotalAmount);
        var grandTotal = items.Sum(i => i.ItemType == FolioItemType.Discount ? -i.TotalAmount : i.TotalAmount);
        var paid = payments.Sum(p => p.PaymentType == PaymentType.Refund ? -p.Amount : p.Amount);

        return new FolioSummaryDto
        {
            ReservationId = res.Id,
            ReservationCode = res.ReservationCode,
            GuestName = res.Guest?.FullName ?? "",
            GuestIdentity = res.Guest?.IdentityNumber ?? "",
            RoomNumber = res.Room?.RoomNumber ?? "",
            RoomTypeName = res.Room?.RoomType?.Name ?? "",
            CheckInDate = res.CheckInDate,
            CheckOutDate = res.CheckOutDate,
            Status = res.Status,
            SubTotal = subTotal,
            VatAmount = vatTotal,
            DiscountAmount = discount,
            GrandTotal = grandTotal,
            TotalPaid = paid,
            Balance = grandTotal - paid,
            Items = items,
            Payments = payments
        };
    }

    public async Task<ServiceResult> AddFolioItemAsync(int reservationId, int? serviceId, FolioItemType itemType, string description, decimal quantity, decimal unitPrice, decimal vatRate)
    {
        if (quantity <= 0) return ServiceResult.Fail("Miktar sıfırdan büyük olmalıdır.");
        if (unitPrice <= 0) return ServiceResult.Fail("Birim fiyat sıfırdan büyük olmalıdır.");
        if (string.IsNullOrWhiteSpace(description)) return ServiceResult.Fail("Açıklama boş bırakılamaz.");

        try
        {
            await using var db = _dbFactory();
            var res = await db.Reservations.Include(r => r.Room).FirstOrDefaultAsync(r => r.Id == reservationId);
            if (res == null) return ServiceResult.Fail("Rezervasyon bulunamadı.");
            if (res.Status is ReservationStatus.Cancelled or ReservationStatus.NoShow)
                return ServiceResult.Fail("İptal edilmiş rezervasyona harcama eklenemez.");

            var total = Math.Round(quantity * unitPrice, 2);
            var sub = Math.Round(total / (1 + vatRate / 100m), 2);
            db.FolioItems.Add(new FolioItem
            {
                ReservationId = reservationId,
                ServiceDefinitionId = serviceId,
                ItemType = itemType,
                Description = description.Trim(),
                Quantity = quantity,
                UnitPrice = unitPrice,
                VatRate = vatRate,
                SubTotal = sub,
                VatAmount = total - sub,
                TotalAmount = total,
                TransactionDate = DateTime.Now,
                AddedByUserId = AppSession.CurrentUser?.Id
            });

            await LogHelper.AddAsync(db, "Folio", "Harcama Eklendi", $"{res.ReservationCode} - {description} ({total:N2} ₺)");
            await db.SaveChangesAsync();
            return ServiceResult.Ok("Harcama folyo hesabına eklendi.");
        }
        catch (Exception ex)
        {
            FileLogger.Error("Folio kalem ekleme hatası", ex);
            return ServiceResult.Fail($"Harcama eklenemedi: {ex.Message}");
        }
    }

    public async Task<ServiceResult> DeleteFolioItemAsync(int folioItemId)
    {
        try
        {
            await using var db = _dbFactory();
            var item = await db.FolioItems.Include(f => f.Reservation).FirstOrDefaultAsync(f => f.Id == folioItemId);
            if (item == null) return ServiceResult.Fail("Folyo kalemi bulunamadı.");
            if (item.ItemType == FolioItemType.Accommodation)
                return ServiceResult.Fail("Ana konaklama kalemi silinemez. Rezervasyon düzenleme ekranını kullanınız.");
            if (item.Reservation?.Status == ReservationStatus.CheckedOut)
                return ServiceResult.Fail("Check-out yapılmış rezervasyonun folyo kalemleri silinemez.");

            db.FolioItems.Remove(item);
            await LogHelper.AddAsync(db, "Folio", "Harcama Silindi", $"{item.Description} ({item.TotalAmount:N2} ₺)");
            await db.SaveChangesAsync();
            return ServiceResult.Ok("Folyo kalemi silindi.");
        }
        catch (Exception ex)
        {
            FileLogger.Error("Folio silme hatası", ex);
            return ServiceResult.Fail($"Silme işlemi başarısız: {ex.Message}");
        }
    }
}

public class PaymentService
{
    private readonly Func<OtelDbContext> _dbFactory;

    public PaymentService(Func<OtelDbContext> dbFactory) => _dbFactory = dbFactory;

    public async Task<List<PaymentListDto>> GetAllPaymentsAsync(DateTime? from = null, DateTime? to = null)
    {
        await using var db = _dbFactory();
        var q = db.Payments
            .Include(p => p.Reservation).ThenInclude(r => r!.Guest)
            .Include(p => p.Reservation).ThenInclude(r => r!.Room)
            .Include(p => p.ReceivedByUser)
            .AsQueryable();

        if (from.HasValue) q = q.Where(p => p.PaymentDate.Date >= from.Value.Date);
        if (to.HasValue) q = q.Where(p => p.PaymentDate.Date <= to.Value.Date);

        var list = await q.OrderByDescending(p => p.PaymentDate).ToListAsync();
        return list.Select(p => new PaymentListDto
        {
            Id = p.Id,
            ReservationId = p.ReservationId,
            ReservationCode = p.Reservation?.ReservationCode ?? "",
            GuestName = p.Reservation?.Guest?.FullName ?? "",
            RoomNumber = p.Reservation?.Room?.RoomNumber ?? "",
            Amount = p.Amount,
            Method = p.Method,
            PaymentType = p.PaymentType,
            PaymentDate = p.PaymentDate,
            ReferenceNo = p.ReferenceNo,
            Description = p.Description,
            ReceivedByName = p.ReceivedByUser?.FullName ?? "Sistem"
        }).ToList();
    }

    public async Task<ServiceResult> AddPaymentAsync(int reservationId, decimal amount, PaymentMethod method, PaymentType type, string? referenceNo, string? description)
    {
        if (amount <= 0)
            return ServiceResult.Fail("Ödeme tutarı sıfırdan büyük olmalıdır.");

        try
        {
            await using var db = _dbFactory();
            var res = await db.Reservations.FirstOrDefaultAsync(r => r.Id == reservationId);
            if (res == null) return ServiceResult.Fail("Rezervasyon bulunamadı.");

            db.Payments.Add(new Payment
            {
                ReservationId = reservationId,
                Amount = amount,
                Method = method,
                PaymentType = type,
                PaymentDate = DateTime.Now,
                ReferenceNo = string.IsNullOrWhiteSpace(referenceNo) ? $"ODM-{DateTime.Now:yyyyMMddHHmmss}" : referenceNo.Trim(),
                Description = description?.Trim() ?? $"{type.ToTurkish()} ({method.ToTurkish()})",
                ReceivedByUserId = AppSession.CurrentUser?.Id
            });

            if (type == PaymentType.Deposit)
                res.PrePayment += amount;

            await LogHelper.AddAsync(db, "Ödemeler", "Ödeme Alındı", $"{res.ReservationCode} - {amount:N2} ₺ ({method.ToTurkish()})");
            await db.SaveChangesAsync();
            return ServiceResult.Ok($"{amount:N2} ₺ ödeme başarıyla kaydedildi.");
        }
        catch (Exception ex)
        {
            FileLogger.Error("Ödeme kayıt hatası", ex);
            return ServiceResult.Fail($"Ödeme kaydedilemedi: {ex.Message}");
        }
    }

    public async Task<ServiceResult> DeletePaymentAsync(int paymentId)
    {
        try
        {
            await using var db = _dbFactory();
            var p = await db.Payments.Include(x => x.Reservation).FirstOrDefaultAsync(x => x.Id == paymentId);
            if (p == null) return ServiceResult.Fail("Ödeme kaydı bulunamadı.");
            if (p.Reservation?.Status == ReservationStatus.CheckedOut)
                return ServiceResult.Fail("Faturalanmış/çıkışı yapılmış konaklamanın ödeme kaydı silinemez.");

            db.Payments.Remove(p);
            await LogHelper.AddAsync(db, "Ödemeler", "Ödeme Silindi", $"{p.ReferenceNo} ({p.Amount:N2} ₺)");
            await db.SaveChangesAsync();
            return ServiceResult.Ok("Ödeme kaydı silindi.");
        }
        catch (Exception ex)
        {
            FileLogger.Error("Ödeme silme hatası", ex);
            return ServiceResult.Fail($"Ödeme silinemedi: {ex.Message}");
        }
    }

    public async Task<InvoicePrintDto?> BuildInvoicePrintDtoAsync(int reservationId)
    {
        await using var db = _dbFactory();
        var setting = await db.HotelSettings.FirstOrDefaultAsync() ?? new HotelSetting();
        var res = await db.Reservations
            .Include(r => r.Guest)
            .Include(r => r.Room).ThenInclude(rm => rm!.RoomType)
            .Include(r => r.FolioItems).ThenInclude(f => f.ServiceDefinition)
            .Include(r => r.FolioItems).ThenInclude(f => f.AddedByUser)
            .Include(r => r.Payments).ThenInclude(p => p.ReceivedByUser)
            .Include(r => r.Invoices)
            .FirstOrDefaultAsync(r => r.Id == reservationId);

        if (res == null) return null;

        var existingInv = res.Invoices.OrderByDescending(i => i.IssueDate).FirstOrDefault();
        var items = res.FolioItems.OrderBy(f => f.TransactionDate).Select(f => new FolioItemDto
        {
            Id = f.Id,
            ReservationId = f.ReservationId,
            ItemType = f.ItemType,
            CategoryName = f.ServiceDefinition?.Category.ToTurkish() ?? f.ItemType.ToTurkish(),
            Description = f.Description,
            Quantity = f.Quantity,
            UnitPrice = f.UnitPrice,
            VatRate = f.VatRate,
            SubTotal = f.SubTotal,
            VatAmount = f.VatAmount,
            TotalAmount = f.TotalAmount,
            TransactionDate = f.TransactionDate,
            AddedByName = f.AddedByUser?.FullName ?? ""
        }).ToList();

        var payments = res.Payments.OrderBy(p => p.PaymentDate).Select(p => new PaymentListDto
        {
            Id = p.Id,
            ReservationId = p.ReservationId,
            Amount = p.Amount,
            Method = p.Method,
            PaymentType = p.PaymentType,
            PaymentDate = p.PaymentDate,
            ReferenceNo = p.ReferenceNo,
            Description = p.Description,
            ReceivedByName = p.ReceivedByUser?.FullName ?? ""
        }).ToList();

        var subTotal = items.Sum(i => i.ItemType == FolioItemType.Discount ? -i.SubTotal : i.SubTotal);
        var vatAmount = items.Sum(i => i.ItemType == FolioItemType.Discount ? -i.VatAmount : i.VatAmount);
        var discount = items.Where(i => i.ItemType == FolioItemType.Discount).Sum(i => i.TotalAmount);
        var grandTotal = items.Sum(i => i.ItemType == FolioItemType.Discount ? -i.TotalAmount : i.TotalAmount);
        var paid = payments.Sum(p => p.PaymentType == PaymentType.Refund ? -p.Amount : p.Amount);

        return new InvoicePrintDto
        {
            HotelName = setting.HotelName,
            HotelAddress = setting.Address,
            HotelPhone = setting.Phone,
            HotelEmail = setting.Email,
            HotelWebsite = setting.Website,
            TaxOffice = setting.TaxOffice,
            TaxNumber = setting.TaxNumber,
            InvoiceNumber = existingInv?.InvoiceNumber ?? $"TASLAK-{res.ReservationCode}",
            IssueDate = existingInv?.IssueDate ?? DateTime.Now,
            ReservationCode = res.ReservationCode,
            GuestName = res.Guest?.FullName ?? "",
            GuestIdentity = res.Guest?.IdentityNumber ?? "",
            GuestPhone = res.Guest?.Phone ?? "",
            GuestAddress = res.Guest?.Address ?? "",
            RoomNumber = res.Room?.RoomNumber ?? "",
            RoomTypeName = res.Room?.RoomType?.Name ?? "",
            CheckInDate = res.CheckInDate,
            CheckOutDate = res.CheckOutDate,
            Nights = res.Nights,
            BoardTypeDisplay = res.BoardType.ToTurkish(),
            SubTotal = subTotal,
            VatAmount = vatAmount,
            DiscountAmount = discount,
            GrandTotal = grandTotal,
            TotalPaid = paid,
            Balance = grandTotal - paid,
            Items = items,
            Payments = payments
        };
    }

    public async Task<List<Invoice>> GetInvoicesAsync()
    {
        await using var db = _dbFactory();
        return await db.Invoices
            .Include(i => i.Guest)
            .Include(i => i.Reservation).ThenInclude(r => r!.Room)
            .OrderByDescending(i => i.IssueDate)
            .ToListAsync();
    }
}
