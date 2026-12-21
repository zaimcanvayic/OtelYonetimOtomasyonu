using Microsoft.EntityFrameworkCore;
using OtelYonetim.Data.Context;
using OtelYonetim.Entities.DTOs;
using OtelYonetim.Entities.Enums;
using OtelYonetim.Entities.Models;
using OtelYonetim.Services.Helpers;

namespace OtelYonetim.Services.Services;

public class HousekeepingService
{
    private readonly Func<OtelDbContext> _dbFactory;

    public HousekeepingService(Func<OtelDbContext> dbFactory) => _dbFactory = dbFactory;

    public async Task<List<HousekeepingTaskDto>> GetTasksAsync(bool includeReady = true)
    {
        await using var db = _dbFactory();
        var q = db.HousekeepingTasks
            .Include(t => t.Room).ThenInclude(r => r!.RoomType)
            .Include(t => t.AssignedToUser)
            .AsQueryable();

        if (!includeReady)
            q = q.Where(t => t.Status != HousekeepingStatus.Ready);

        var list = await q
            .OrderBy(t => t.Status)
            .ThenByDescending(t => t.Priority)
            .ThenBy(t => t.Room!.RoomNumber)
            .ToListAsync();

        return list.Select(t => new HousekeepingTaskDto
        {
            Id = t.Id,
            RoomId = t.RoomId,
            RoomNumber = t.Room?.RoomNumber ?? "",
            Floor = t.Room?.Floor ?? 0,
            RoomTypeName = t.Room?.RoomType?.Name ?? "",
            RoomStatus = t.Room?.Status ?? RoomStatus.Available,
            AssignedToUserId = t.AssignedToUserId,
            AssignedToName = t.AssignedToUser?.FullName ?? "Atanmadı",
            Status = t.Status,
            Priority = t.Priority,
            Notes = t.Notes,
            CreatedAt = t.CreatedAt,
            StartedAt = t.StartedAt,
            CompletedAt = t.CompletedAt
        }).ToList();
    }

    public async Task<ServiceResult> CreateTaskAsync(int roomId, int? assignedUserId, TaskPriority priority, string? notes)
    {
        try
        {
            await using var db = _dbFactory();
            var room = await db.Rooms.FindAsync(roomId);
            if (room == null) return ServiceResult.Fail("Oda bulunamadı.");

            db.HousekeepingTasks.Add(new HousekeepingTask
            {
                RoomId = roomId,
                AssignedToUserId = assignedUserId,
                Status = HousekeepingStatus.Dirty,
                Priority = priority,
                Notes = notes?.Trim() ?? "",
                CreatedAt = DateTime.Now
            });

            if (room.Status == RoomStatus.Available)
                room.Status = RoomStatus.Dirty;

            await LogHelper.AddAsync(db, "Housekeeping", "Görev Oluşturuldu", $"Oda {room.RoomNumber}");
            await db.SaveChangesAsync();
            return ServiceResult.Ok($"Oda {room.RoomNumber} için temizlik görevi oluşturuldu.");
        }
        catch (Exception ex)
        {
            FileLogger.Error("Housekeeping görev oluşturma hatası", ex);
            return ServiceResult.Fail($"Görev oluşturulamadı: {ex.Message}");
        }
    }

    public async Task<ServiceResult> AssignAndUpdateAsync(int taskId, int? assignedUserId, HousekeepingStatus newStatus, TaskPriority priority, string? notes = null)
    {
        try
        {
            await using var db = _dbFactory();
            var task = await db.HousekeepingTasks.Include(t => t.Room).FirstOrDefaultAsync(t => t.Id == taskId);
            if (task == null) return ServiceResult.Fail("Görev bulunamadı.");

            task.AssignedToUserId = assignedUserId;
            task.Status = newStatus;
            task.Priority = priority;
            if (notes != null) task.Notes = notes.Trim();

            if (newStatus == HousekeepingStatus.Cleaning && task.StartedAt == null)
                task.StartedAt = DateTime.Now;
            if (newStatus == HousekeepingStatus.Ready)
            {
                task.CompletedAt = DateTime.Now;
                if (task.Room != null && task.Room.Status == RoomStatus.Dirty)
                    task.Room.Status = RoomStatus.Available;
            }
            else if (task.Room != null && task.Room.Status == RoomStatus.Available)
            {
                task.Room.Status = RoomStatus.Dirty;
            }

            await LogHelper.AddAsync(db, "Housekeeping", "Durum Güncellendi", $"Oda {task.Room?.RoomNumber} → {newStatus.ToTurkish()}");
            await db.SaveChangesAsync();
            return ServiceResult.Ok($"Oda {task.Room?.RoomNumber} temizlik durumu '{newStatus.ToTurkish()}' olarak güncellendi.");
        }
        catch (Exception ex)
        {
            FileLogger.Error("Housekeeping güncelleme hatası", ex);
            return ServiceResult.Fail($"Güncelleme başarısız: {ex.Message}");
        }
    }
}
