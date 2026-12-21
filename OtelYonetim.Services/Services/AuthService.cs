using Microsoft.EntityFrameworkCore;
using OtelYonetim.Data.Context;
using OtelYonetim.Data.Security;
using OtelYonetim.Entities.DTOs;
using OtelYonetim.Entities.Models;
using OtelYonetim.Services.Helpers;

namespace OtelYonetim.Services.Services;

public class AuthService
{
    private readonly Func<OtelDbContext> _dbFactory;

    public AuthService(Func<OtelDbContext> dbFactory) => _dbFactory = dbFactory;

    public async Task<ServiceResult<User>> LoginAsync(string username, string password)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            return ServiceResult<User>.Fail("Kullanıcı adı ve şifre boş bırakılamaz.");

        try
        {
            await using var db = _dbFactory();
            var user = await db.Users.FirstOrDefaultAsync(u => u.Username == username.Trim());
            if (user == null || !PasswordHasher.Verify(password, user.PasswordHash))
                return ServiceResult<User>.Fail("Kullanıcı adı veya şifre hatalı.");

            if (!user.IsActive)
                return ServiceResult<User>.Fail("Bu kullanıcı hesabı pasif durumdadır. Yönetici ile iletişime geçiniz.");

            user.LastLoginAt = DateTime.Now;
            db.ActivityLogs.Add(new ActivityLog
            {
                UserId = user.Id,
                Username = user.Username,
                Module = "Giriş",
                Action = "Oturum Açıldı",
                Details = $"{user.FullName} ({user.RoleDisplay}) sisteme giriş yaptı."
            });
            await db.SaveChangesAsync();

            AppSession.SetUser(user);
            FileLogger.Info($"Giriş başarılı: {user.Username}");
            return ServiceResult<User>.Ok(user, $"Hoş geldiniz, {user.FullName}.");
        }
        catch (Exception ex)
        {
            FileLogger.Error("Giriş sırasında hata", ex);
            return ServiceResult<User>.Fail($"Giriş sırasında beklenmeyen bir hata oluştu: {ex.Message}");
        }
    }

    public async Task<List<User>> GetAllUsersAsync()
    {
        await using var db = _dbFactory();
        return await db.Users.OrderBy(u => u.Role).ThenBy(u => u.FullName).ToListAsync();
    }

    public async Task<List<User>> GetHousekeepingStaffAsync()
    {
        await using var db = _dbFactory();
        return await db.Users
            .Where(u => u.IsActive && u.Role == Entities.Enums.UserRole.Housekeeping)
            .OrderBy(u => u.FullName)
            .ToListAsync();
    }

    public async Task<ServiceResult<User>> SaveUserAsync(User model, string? newPassword)
    {
        if (string.IsNullOrWhiteSpace(model.Username))
            return ServiceResult<User>.Fail("Kullanıcı adı zorunludur.");
        if (string.IsNullOrWhiteSpace(model.FullName))
            return ServiceResult<User>.Fail("Ad Soyad alanı zorunludur.");
        if (!ValidationHelper.IsValidEmail(model.Email))
            return ServiceResult<User>.Fail("Geçerli bir e-posta adresi giriniz.");
        if (model.Id == 0 && (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 4))
            return ServiceResult<User>.Fail("Yeni kullanıcı için en az 4 karakterli şifre giriniz.");

        try
        {
            await using var db = _dbFactory();
            var exists = await db.Users.AnyAsync(u => u.Username == model.Username.Trim() && u.Id != model.Id);
            if (exists)
                return ServiceResult<User>.Fail("Bu kullanıcı adı zaten kullanılıyor.");

            User entity;
            if (model.Id == 0)
            {
                entity = new User
                {
                    Username = model.Username.Trim(),
                    PasswordHash = PasswordHasher.Hash(newPassword!),
                    FullName = model.FullName.Trim(),
                    Role = model.Role,
                    Email = model.Email.Trim(),
                    Phone = model.Phone.Trim(),
                    IsActive = model.IsActive,
                    CreatedAt = DateTime.Now
                };
                db.Users.Add(entity);
            }
            else
            {
                entity = await db.Users.FindAsync(model.Id) ?? throw new InvalidOperationException("Kullanıcı bulunamadı.");
                entity.Username = model.Username.Trim();
                entity.FullName = model.FullName.Trim();
                entity.Role = model.Role;
                entity.Email = model.Email.Trim();
                entity.Phone = model.Phone.Trim();
                entity.IsActive = model.IsActive;
                if (!string.IsNullOrWhiteSpace(newPassword))
                {
                    if (newPassword.Length < 4)
                        return ServiceResult<User>.Fail("Şifre en az 4 karakter olmalıdır.");
                    entity.PasswordHash = PasswordHasher.Hash(newPassword);
                }
            }

            await LogHelper.AddAsync(db, "Kullanıcılar", model.Id == 0 ? "Kullanıcı Eklendi" : "Kullanıcı Güncellendi", entity.Username);
            await db.SaveChangesAsync();
            return ServiceResult<User>.Ok(entity, "Kullanıcı kaydedildi.");
        }
        catch (Exception ex)
        {
            FileLogger.Error("Kullanıcı kaydı hatası", ex);
            return ServiceResult<User>.Fail($"Kullanıcı kaydedilemedi: {ex.Message}");
        }
    }

    public async Task<ServiceResult> DeleteUserAsync(int id)
    {
        if (AppSession.CurrentUser?.Id == id)
            return ServiceResult.Fail("Aktif oturum açmış kendi hesabınızı silemezsiniz.");

        try
        {
            await using var db = _dbFactory();
            var user = await db.Users.FindAsync(id);
            if (user == null)
                return ServiceResult.Fail("Kullanıcı bulunamadı.");

            if (user.Username.Equals("admin", StringComparison.OrdinalIgnoreCase))
                return ServiceResult.Fail("Varsayılan yönetici hesabı silinemez.");

            db.Users.Remove(user);
            await LogHelper.AddAsync(db, "Kullanıcılar", "Kullanıcı Silindi", user.Username);
            await db.SaveChangesAsync();
            return ServiceResult.Ok("Kullanıcı silindi.");
        }
        catch (Exception ex)
        {
            FileLogger.Error("Kullanıcı silme hatası", ex);
            return ServiceResult.Fail($"Kullanıcı silinemedi: {ex.Message}");
        }
    }
}

public static class LogHelper
{
    public static Task AddAsync(OtelDbContext db, string module, string action, string details)
    {
        db.ActivityLogs.Add(new ActivityLog
        {
            UserId = AppSession.CurrentUser?.Id,
            Username = AppSession.CurrentUser?.Username ?? "Sistem",
            Module = module,
            Action = action,
            Details = details,
            CreatedAt = DateTime.Now
        });
        return Task.CompletedTask;
    }
}
