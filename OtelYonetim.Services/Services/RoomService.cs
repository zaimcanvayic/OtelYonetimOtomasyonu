using Microsoft.EntityFrameworkCore;
using OtelYonetim.Data.Context;
using OtelYonetim.Entities.DTOs;
using OtelYonetim.Entities.Enums;
using OtelYonetim.Entities.Models;
using OtelYonetim.Services.Helpers;

namespace OtelYonetim.Services.Services;

public class RoomService
{
    private readonly Func<OtelDbContext> _dbFactory;

    public RoomService(Func<OtelDbContext> dbFactory) => _dbFactory = dbFactory;

    public async Task<List<RoomType>> GetRoomTypesAsync()
    {
        await using var db = _dbFactory();
        var list = await db.RoomTypes.ToListAsync();
        return list.OrderBy(x => x.BasePrice).ToList();
    }

    public async Task<ServiceResult<RoomType>> SaveRoomTypeAsync(RoomType model)
    {
        if (string.IsNullOrWhiteSpace(model.Name))
            return ServiceResult<RoomType>.Fail("Oda tipi adı zorunludur.");
        if (string.IsNullOrWhiteSpace(model.Code))
            return ServiceResult<RoomType>.Fail("Oda tipi kodu zorunludur.");
        if (model.BasePrice <= 0)
            return ServiceResult<RoomType>.Fail("Taban fiyat sıfırdan büyük olmalıdır.");
        if (model.DefaultCapacity <= 0)
            return ServiceResult<RoomType>.Fail("Kapasite en az 1 olmalıdır.");

        try
        {
            await using var db = _dbFactory();
            var dup = await db.RoomTypes.AnyAsync(x => x.Code == model.Code.Trim().ToUpper() && x.Id != model.Id);
            if (dup)
                return ServiceResult<RoomType>.Fail("Bu oda tipi kodu zaten tanımlı.");

            if (model.Id == 0)
            {
                model.Code = model.Code.Trim().ToUpper();
                model.Name = model.Name.Trim();
                db.RoomTypes.Add(model);
            }
            else
            {
                var entity = await db.RoomTypes.FindAsync(model.Id);
                if (entity == null) return ServiceResult<RoomType>.Fail("Oda tipi bulunamadı.");
                entity.Name = model.Name.Trim();
                entity.Code = model.Code.Trim().ToUpper();
                entity.BasePrice = model.BasePrice;
                entity.DefaultCapacity = model.DefaultCapacity;
                entity.BedInfo = model.BedInfo;
                entity.AreaSqm = model.AreaSqm;
                entity.Amenities = model.Amenities;
                entity.Description = model.Description;
                entity.ColorHex = model.ColorHex;
            }

            await LogHelper.AddAsync(db, "Oda Yönetimi", model.Id == 0 ? "Oda Tipi Eklendi" : "Oda Tipi Güncellendi", model.Name);
            await db.SaveChangesAsync();
            return ServiceResult<RoomType>.Ok(model, "Oda tipi kaydedildi.");
        }
        catch (Exception ex)
        {
            FileLogger.Error("Oda tipi kayıt hatası", ex);
            return ServiceResult<RoomType>.Fail($"Oda tipi kaydedilemedi: {ex.Message}");
        }
    }

    public async Task<ServiceResult> DeleteRoomTypeAsync(int id)
    {
        try
        {
            await using var db = _dbFactory();
            var hasRooms = await db.Rooms.AnyAsync(r => r.RoomTypeId == id);
            if (hasRooms)
                return ServiceResult.Fail("Bu oda tipine bağlı odalar mevcut olduğundan silinemez.");

            var entity = await db.RoomTypes.FindAsync(id);
            if (entity == null) return ServiceResult.Fail("Oda tipi bulunamadı.");
            db.RoomTypes.Remove(entity);
            await LogHelper.AddAsync(db, "Oda Yönetimi", "Oda Tipi Silindi", entity.Name);
            await db.SaveChangesAsync();
            return ServiceResult.Ok("Oda tipi silindi.");
        }
        catch (Exception ex)
        {
            FileLogger.Error("Oda tipi silme hatası", ex);
            return ServiceResult.Fail($"Oda tipi silinemedi: {ex.Message}");
        }
    }

    public async Task<List<RoomListDto>> GetRoomsAsync()
    {
        await using var db = _dbFactory();
        var activeGuests = await db.Reservations
            .Where(r => r.Status == ReservationStatus.CheckedIn)
            .Select(r => new { r.RoomId, GuestName = r.Guest!.FirstName + " " + r.Guest.LastName })
            .ToListAsync();

        var guestMap = activeGuests
            .GroupBy(x => x.RoomId)
            .ToDictionary(g => g.Key, g => g.First().GuestName);

        var rooms = await db.Rooms
            .Include(r => r.RoomType)
            .OrderBy(r => r.Floor)
            .ThenBy(r => r.RoomNumber)
            .ToListAsync();

        return rooms.Select(r => new RoomListDto
        {
            Id = r.Id,
            RoomNumber = r.RoomNumber,
            Floor = r.Floor,
            RoomTypeId = r.RoomTypeId,
            RoomTypeName = r.RoomType?.Name ?? "",
            Capacity = r.Capacity,
            NightlyPrice = r.NightlyPrice,
            Features = r.Features,
            Status = r.Status,
            IsActive = r.IsActive,
            Notes = r.Notes,
            CurrentGuestName = guestMap.GetValueOrDefault(r.Id, ""),
            ColorHex = r.RoomType?.ColorHex ?? "#2563EB"
        }).ToList();
    }

    public async Task<ServiceResult<Room>> SaveRoomAsync(Room model)
    {
        if (string.IsNullOrWhiteSpace(model.RoomNumber))
            return ServiceResult<Room>.Fail("Oda numarası zorunludur.");
        if (model.Floor <= 0)
            return ServiceResult<Room>.Fail("Kat bilgisi en az 1 olmalıdır.");
        if (model.Capacity <= 0)
            return ServiceResult<Room>.Fail("Kapasite en az 1 olmalıdır.");
        if (model.NightlyPrice <= 0)
            return ServiceResult<Room>.Fail("Gecelik fiyat sıfırdan büyük olmalıdır.");

        try
        {
            await using var db = _dbFactory();
            var dup = await db.Rooms.AnyAsync(r => r.RoomNumber == model.RoomNumber.Trim() && r.Id != model.Id);
            if (dup)
                return ServiceResult<Room>.Fail("Bu oda numarası zaten kayıtlı.");

            if (model.Id == 0)
            {
                model.RoomNumber = model.RoomNumber.Trim();
                db.Rooms.Add(model);
            }
            else
            {
                var entity = await db.Rooms.FindAsync(model.Id);
                if (entity == null) return ServiceResult<Room>.Fail("Oda bulunamadı.");

                // Prevent marking an occupied room available while CheckedIn reservation exists
                if (entity.Status == RoomStatus.Occupied && model.Status != RoomStatus.Occupied)
                {
                    var hasActive = await db.Reservations.AnyAsync(r => r.RoomId == entity.Id && r.Status == ReservationStatus.CheckedIn);
                    if (hasActive)
                        return ServiceResult<Room>.Fail("Bu odada aktif konaklayan misafir var. Durumu değiştirmek için önce check-out veya oda değişimi yapınız.");
                }

                entity.RoomNumber = model.RoomNumber.Trim();
                entity.Floor = model.Floor;
                entity.RoomTypeId = model.RoomTypeId;
                entity.Capacity = model.Capacity;
                entity.NightlyPrice = model.NightlyPrice;
                entity.Features = model.Features;
                entity.Status = model.Status;
                entity.IsActive = model.IsActive;
                entity.Notes = model.Notes;

                // Ensure housekeeping task exists if marked Dirty
                if (model.Status == RoomStatus.Dirty)
                {
                    var hasOpenTask = await db.HousekeepingTasks.AnyAsync(t => t.RoomId == entity.Id && t.Status != HousekeepingStatus.Ready);
                    if (!hasOpenTask)
                    {
                        db.HousekeepingTasks.Add(new HousekeepingTask
                        {
                            RoomId = entity.Id,
                            Status = HousekeepingStatus.Dirty,
                            Priority = TaskPriority.Normal,
                            Notes = "Oda durumu manuel olarak kirli işaretlendi."
                        });
                    }
                }
            }

            await LogHelper.AddAsync(db, "Oda Yönetimi", model.Id == 0 ? "Oda Eklendi" : "Oda Güncellendi", $"Oda {model.RoomNumber}");
            await db.SaveChangesAsync();
            return ServiceResult<Room>.Ok(model, "Oda kaydedildi.");
        }
        catch (Exception ex)
        {
            FileLogger.Error("Oda kayıt hatası", ex);
            return ServiceResult<Room>.Fail($"Oda kaydedilemedi: {ex.Message}");
        }
    }

    public async Task<ServiceResult> DeleteRoomAsync(int id)
    {
        try
        {
            await using var db = _dbFactory();
            var hasRes = await db.Reservations.AnyAsync(r => r.RoomId == id);
            if (hasRes)
                return ServiceResult.Fail("Bu odaya ait rezervasyon kayıtları olduğu için silinemez. İsterseniz odayı pasife alabilirsiniz.");

            var entity = await db.Rooms.FindAsync(id);
            if (entity == null) return ServiceResult.Fail("Oda bulunamadı.");
            db.Rooms.Remove(entity);
            await LogHelper.AddAsync(db, "Oda Yönetimi", "Oda Silindi", $"Oda {entity.RoomNumber}");
            await db.SaveChangesAsync();
            return ServiceResult.Ok("Oda silindi.");
        }
        catch (Exception ex)
        {
            FileLogger.Error("Oda silme hatası", ex);
            return ServiceResult.Fail($"Oda silinemedi: {ex.Message}");
        }
    }

    public async Task<ServiceResult> UpdateRoomStatusAsync(int roomId, RoomStatus newStatus, string? note = null)
    {
        try
        {
            await using var db = _dbFactory();
            var room = await db.Rooms.FindAsync(roomId);
            if (room == null) return ServiceResult.Fail("Oda bulunamadı.");

            if (room.Status == RoomStatus.Occupied && newStatus != RoomStatus.Occupied)
            {
                var hasActive = await db.Reservations.AnyAsync(r => r.RoomId == roomId && r.Status == ReservationStatus.CheckedIn);
                if (hasActive)
                    return ServiceResult.Fail("Aktif misafiri olan odanın durumu doğrudan değiştirilemez.");
            }

            room.Status = newStatus;
            if (note != null) room.Notes = note;

            if (newStatus == RoomStatus.Dirty)
            {
                var hasOpen = await db.HousekeepingTasks.AnyAsync(t => t.RoomId == roomId && t.Status != HousekeepingStatus.Ready);
                if (!hasOpen)
                {
                    db.HousekeepingTasks.Add(new HousekeepingTask
                    {
                        RoomId = roomId,
                        Status = HousekeepingStatus.Dirty,
                        Priority = TaskPriority.Normal,
                        Notes = string.IsNullOrWhiteSpace(note) ? "Temizlik bekliyor." : note
                    });
                }
            }
            else if (newStatus == RoomStatus.Available)
            {
                var openTasks = await db.HousekeepingTasks.Where(t => t.RoomId == roomId && t.Status != HousekeepingStatus.Ready).ToListAsync();
                foreach (var t in openTasks)
                {
                    t.Status = HousekeepingStatus.Ready;
                    t.CompletedAt = DateTime.Now;
                }
            }

            await LogHelper.AddAsync(db, "Oda Yönetimi", "Durum Güncellendi", $"Oda {room.RoomNumber} -> {newStatus.ToTurkish()}");
            await db.SaveChangesAsync();
            return ServiceResult.Ok($"Oda {room.RoomNumber} durumu '{newStatus.ToTurkish()}' olarak güncellendi.");
        }
        catch (Exception ex)
        {
            FileLogger.Error("Oda durum güncelleme hatası", ex);
            return ServiceResult.Fail($"Durum güncellenemedi: {ex.Message}");
        }
    }

    public async Task<List<RoomListDto>> GetAvailableRoomsAsync(DateTime checkIn, DateTime checkOut, int? roomTypeId = null, int? minCapacity = null, int? excludeReservationId = null)
    {
        await using var db = _dbFactory();
        var start = checkIn.Date;
        var end = checkOut.Date;

        var busyRoomIds = await db.Reservations
            .Where(r => r.Id != (excludeReservationId ?? 0)
                && r.Status != ReservationStatus.Cancelled
                && r.Status != ReservationStatus.NoShow
                && r.Status != ReservationStatus.CheckedOut
                && r.CheckInDate.Date < end
                && r.CheckOutDate.Date > start)
            .Select(r => r.RoomId)
            .Distinct()
            .ToListAsync();

        var query = db.Rooms
            .Include(r => r.RoomType)
            .Where(r => r.IsActive && r.Status != RoomStatus.Maintenance && !busyRoomIds.Contains(r.Id));

        if (roomTypeId.HasValue && roomTypeId > 0)
            query = query.Where(r => r.RoomTypeId == roomTypeId.Value);

        if (minCapacity.HasValue && minCapacity > 0)
            query = query.Where(r => r.Capacity >= minCapacity.Value);

        var rooms = await query.OrderBy(r => r.Floor).ThenBy(r => r.RoomNumber).ToListAsync();
        return rooms.Select(r => new RoomListDto
        {
            Id = r.Id,
            RoomNumber = r.RoomNumber,
            Floor = r.Floor,
            RoomTypeId = r.RoomTypeId,
            RoomTypeName = r.RoomType?.Name ?? "",
            Capacity = r.Capacity,
            NightlyPrice = r.NightlyPrice,
            Features = r.Features,
            Status = r.Status,
            IsActive = r.IsActive,
            Notes = r.Notes,
            ColorHex = r.RoomType?.ColorHex ?? "#2563EB"
        }).ToList();
    }
}
