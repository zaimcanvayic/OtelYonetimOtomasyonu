using System.Globalization;
using DevExpress.LookAndFeel;
using DevExpress.Skins;
using DevExpress.UserSkins;
using DevExpress.XtraEditors;
using DevExpress.XtraSplashScreen;
using OtelYonetim.Services;
using OtelYonetim.Services.Helpers;
using OtelYonetim.UI.Forms;
using OtelYonetim.UI.Helpers;

namespace OtelYonetim.UI;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // Türkçe yerelleştirme (tarih: gg.AA.yyyy, para: ₺)
        var tr = new CultureInfo("tr-TR");
        CultureInfo.DefaultThreadCurrentCulture = tr;
        CultureInfo.DefaultThreadCurrentUICulture = tr;
        Thread.CurrentThread.CurrentCulture = tr;
        Thread.CurrentThread.CurrentUICulture = tr;

        ApplicationConfiguration.Initialize();

        // Modern DevExpress görünümü (WXI)
        SkinManager.EnableFormSkins();
        WindowsFormsSettings.SetDPIAware();
        WindowsFormsSettings.ForceDirectXPaint();
        UserLookAndFeel.Default.SetSkinStyle("WXI", "Clearness");

        // Global hata yakalayıcı
        Application.ThreadException += (s, e) =>
        {
            FileLogger.Error("UI ThreadException", e.Exception);
            UiHelper.ShowError($"Beklenmeyen bir hata oluştu:\n{e.Exception.Message}");
        };
        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
        {
            if (e.ExceptionObject is Exception ex)
                FileLogger.Error("UnhandledException", ex);
        };

        var services = new AppServices();

        try
        {
            // Splash Screen + Veritabanı ilk kurulum / migration / seed
            SplashScreenManager.ShowForm(typeof(AppSplashScreen), true, true);
            SplashScreenManager.Default?.SendCommand(null, "Veritabanı ve örnek veriler hazırlanıyor...");

            services.InitializeDatabaseAsync().GetAwaiter().GetResult();

            var setting = services.Settings.GetSettingsAsync().GetAwaiter().GetResult();
            if (!string.IsNullOrWhiteSpace(setting.ThemeName))
            {
                try
                {
                    UserLookAndFeel.Default.SetSkinStyle(setting.ThemeName, string.IsNullOrWhiteSpace(setting.PaletteName) ? "" : setting.PaletteName);
                }
                catch
                {
                    UserLookAndFeel.Default.SetSkinStyle("WXI", "Clearness");
                }
            }

            SplashScreenManager.Default?.SendCommand(null, "Uygulama hazır!");
            Thread.Sleep(350);
        }
        catch (Exception ex)
        {
            FileLogger.Error("Başlatma hatası", ex);
            if (SplashScreenManager.Default?.IsSplashFormVisible == true)
                SplashScreenManager.CloseForm(false);
            UiHelper.ShowError($"Veritabanı başlatılamadı:\n{ex.Message}", "Başlatma Hatası");
            return;
        }
        finally
        {
            if (SplashScreenManager.Default?.IsSplashFormVisible == true)
                SplashScreenManager.CloseForm(false);
        }

        // Giriş -> Ana Form (Çıkış yapılırsa tekrar giriş ekranına döner)
        while (true)
        {
            using var login = new LoginForm(services);
            if (login.ShowDialog() != DialogResult.OK)
                break;

            using var main = new MainForm(services);
            Application.Run(main);
            if (!main.ShouldLogout)
                break;

            AppSession.SetUser(null);
        }
    }
}