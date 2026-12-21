using Microsoft.EntityFrameworkCore;
using OtelYonetim.Data.Context;
using OtelYonetim.Entities.DTOs;
using OtelYonetim.Entities.Models;
using OtelYonetim.Services.Helpers;

namespace OtelYonetim.Services.Services;

public class SettingsService
{
    private readonly Func<OtelDbContext> _dbFactory;

    public SettingsService(Func<OtelDbContext> dbFactory) => _dbFactory = dbFactory;

    public async Task<HotelSetting> GetSettingsAsync()
    {
        await using var db = _dbFactory();
        var s = await db.HotelSettings.FirstOrDefaultAsync();
        if (s == null)
        {
            s = new HotelSetting();
            db.HotelSettings.Add(s);
            await db.SaveChangesAsync();
        }
        AppSession.CurrencySymbol = s.CurrencySymbol;
        return s;
    }

    public async Task<ServiceResult> SaveSettingsAsync(HotelSetting model)
    {
        if (string.IsNullOrWhiteSpace(model.HotelName))
            return ServiceResult.Fail("Otel adı zorunludur.");
        if (!ValidationHelper.IsValidEmail(model.Email))
            return ServiceResult.Fail("Geçerli bir e-posta adresi giriniz.");
        if (model.DefaultVatRate < 0 || model.DefaultVatRate > 100)
            return ServiceResult.Fail("KDV oranı 0-100 arasında olmalıdır.");
        if (model.SeasonalMultiplier <= 0 || model.SeasonalMultiplier > 10)
            return ServiceResult.Fail("Sezonluk fiyat çarpanı 0.1 ile 10 arasında olmalıdır.");

        try
        {
            await using var db = _dbFactory();
            var entity = await db.HotelSettings.FirstOrDefaultAsync();
            if (entity == null)
            {
                db.HotelSettings.Add(model);
            }
            else
            {
                entity.HotelName = model.HotelName.Trim();
                entity.Address = model.Address.Trim();
                entity.Phone = model.Phone.Trim();
                entity.Email = model.Email.Trim();
                entity.Website = model.Website.Trim();
                entity.TaxOffice = model.TaxOffice.Trim();
                entity.TaxNumber = model.TaxNumber.Trim();
                entity.CurrencySymbol = string.IsNullOrWhiteSpace(model.CurrencySymbol) ? "₺" : model.CurrencySymbol.Trim();
                entity.DefaultVatRate = model.DefaultVatRate;
                entity.SeasonalMultiplier = model.SeasonalMultiplier;
                entity.SeasonName = model.SeasonName.Trim();
                entity.CheckInTime = model.CheckInTime.Trim();
                entity.CheckOutTime = model.CheckOutTime.Trim();
                entity.EarlyCheckInFeePercent = model.EarlyCheckInFeePercent;
                entity.LateCheckOutFeePercent = model.LateCheckOutFeePercent;
                entity.InvoicePrefix = model.InvoicePrefix.Trim().ToUpperInvariant();
                entity.ReservationPrefix = model.ReservationPrefix.Trim().ToUpperInvariant();
                entity.ThemeName = model.ThemeName;
                entity.PaletteName = model.PaletteName;
                entity.UpdatedAt = DateTime.Now;
            }

            AppSession.CurrencySymbol = model.CurrencySymbol;
            await LogHelper.AddAsync(db, "Ayarlar", "Ayarlar Güncellendi", $"{model.HotelName} | KDV: %{model.DefaultVatRate} | Çarpan: x{model.SeasonalMultiplier}");
            await db.SaveChangesAsync();
            return ServiceResult.Ok("Otel ayarları kaydedildi.");
        }
        catch (Exception ex)
        {
            FileLogger.Error("Ayar kaydetme hatası", ex);
            return ServiceResult.Fail($"Ayarlar kaydedilemedi: {ex.Message}");
        }
    }

    public async Task SaveThemeAsync(string themeName, string paletteName)
    {
        try
        {
            await using var db = _dbFactory();
            var entity = await db.HotelSettings.FirstOrDefaultAsync();
            if (entity != null)
            {
                entity.ThemeName = themeName;
                entity.PaletteName = paletteName;
                await db.SaveChangesAsync();
            }
        }
        catch (Exception ex)
        {
            FileLogger.Error("Tema kaydetme hatası", ex);
        }
    }

    public async Task<ServiceResult<string>> BackupDatabaseAsync(string destinationFolder)
    {
        try
        {
            var src = DatabasePathHelper.GetDatabasePath();
            if (!File.Exists(src))
                return ServiceResult<string>.Fail("Veritabanı dosyası bulunamadı.");

            Directory.CreateDirectory(destinationFolder);
            var backupFile = Path.Combine(destinationFolder, $"OtelYonetim_Yedek_{DateTime.Now:yyyyMMdd_HHmmss}.db");

            await using (var db = _dbFactory())
            {
                await db.Database.ExecuteSqlRawAsync("PRAGMA wal_checkpoint(FULL);");
            }

            File.Copy(src, backupFile, overwrite: true);

            await using (var db = _dbFactory())
            {
                var entity = await db.HotelSettings.FirstOrDefaultAsync();
                if (entity != null) entity.LastBackupAt = DateTime.Now;
                await LogHelper.AddAsync(db, "Ayarlar", "Veritabanı Yedeklendi", backupFile);
                await db.SaveChangesAsync();
            }

            return ServiceResult<string>.Ok(backupFile, $"Veritabanı başarıyla yedeklendi:\n{backupFile}");
        }
        catch (Exception ex)
        {
            FileLogger.Error("Yedekleme hatası", ex);
            return ServiceResult<string>.Fail($"Yedekleme başarısız: {ex.Message}");
        }
    }

    public async Task<List<ActivityLog>> GetRecentLogsAsync(int take = 200)
    {
        await using var db = _dbFactory();
        return await db.ActivityLogs.OrderByDescending(l => l.CreatedAt).Take(take).ToListAsync();
    }
}
