using System.Drawing;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraLayout;
using DevExpress.XtraTab;
using OtelYonetim.Entities.Models;
using OtelYonetim.Services;
using OtelYonetim.UI.Forms;
using OtelYonetim.UI.Helpers;

namespace OtelYonetim.UI.Controls;

public class SettingsControl : XtraUserControl
{
    private readonly AppServices _services;
    private readonly XtraTabControl _tabs = new() { Dock = DockStyle.Fill };
    private HotelSetting _setting = new();

    private readonly TextEdit _txtName = new();
    private readonly TextEdit _txtAddress = new();
    private readonly TextEdit _txtPhone = new();
    private readonly TextEdit _txtEmail = new();
    private readonly TextEdit _txtWebsite = new();
    private readonly TextEdit _txtTaxOffice = new();
    private readonly TextEdit _txtTaxNo = new();
    private readonly SpinEdit _spnVat = new();
    private readonly SpinEdit _spnMultiplier = new();
    private readonly TextEdit _txtSeason = new();
    private readonly TextEdit _txtCheckInTime = new();
    private readonly TextEdit _txtCheckOutTime = new();
    private readonly SpinEdit _spnEarlyPct = new();
    private readonly SpinEdit _spnLatePct = new();
    private readonly LabelControl _lblBackup = new();

    private readonly GridControl _grdUsers = new() { Dock = DockStyle.Fill };
    private readonly GridView _vwUsers = new();
    private readonly GridControl _grdLogs = new() { Dock = DockStyle.Fill };
    private readonly GridView _vwLogs = new();

    public SettingsControl(AppServices services)
    {
        _services = services;
        Dock = DockStyle.Fill;

        var header = UiHelper.CreateModuleHeader(
            "Sistem Ayarları ve Yönetim",
            "Otel bilgileri, KDV oranı, sezonluk çarpan, veritabanı yedekleme, kullanıcılar ve işlem kayıtları",
            "settings",
            UiTheme.Maintenance,
            out var actions);

        var btnBackup = UiHelper.CreateToolbarButton("Veritabanı Yedekle", "backup", UiTheme.Teal, 150);
        btnBackup.Click += async (s, e) => await BackupAsync();
        var btnSave = UiHelper.CreateToolbarButton("Ayarları Kaydet", "check", UiTheme.Available, 130);
        btnSave.Click += async (s, e) => await SaveSettingsAsync();

        actions.Controls.AddRange(new Control[] { btnBackup, btnSave });

        // Tab 1: Otel & Finansal Ayarlar
        var tabGeneral = new XtraTabPage { Text = "Otel Bilgileri ve Finansal Parametreler" };
        var lc = new LayoutControl { Dock = DockStyle.Fill };
        var root = lc.Root;
        root.Padding = new DevExpress.XtraLayout.Utils.Padding(16);

        _spnVat.Properties.MinValue = 0; _spnVat.Properties.MaxValue = 100;
        _spnMultiplier.Properties.MinValue = 0.5m; _spnMultiplier.Properties.MaxValue = 5.0m; _spnMultiplier.Properties.Increment = 0.1m;
        _spnEarlyPct.Properties.MinValue = 0; _spnEarlyPct.Properties.MaxValue = 100;
        _spnLatePct.Properties.MinValue = 0; _spnLatePct.Properties.MaxValue = 100;

        var grpHotel = root.AddGroup("Otel Kurumsal Bilgileri");
        grpHotel.AddItem("Otel Adı *", _txtName);
        grpHotel.AddItem("Adres", _txtAddress);
        grpHotel.AddItem("Telefon", _txtPhone);
        grpHotel.AddItem("E-posta", _txtEmail);
        grpHotel.AddItem("Web Sitesi", _txtWebsite);
        grpHotel.AddItem("Vergi Dairesi", _txtTaxOffice);
        grpHotel.AddItem("Vergi Numarası", _txtTaxNo);

        var grpFin = root.AddGroup("Fiyatlandırma ve Operasyon Kuralları");
        grpFin.AddItem("Varsayılan KDV Oranı (%)", _spnVat);
        grpFin.AddItem("Sezonluk Fiyat Çarpanı (x)", _spnMultiplier);
        grpFin.AddItem("Aktif Sezon Adı", _txtSeason);
        grpFin.AddItem("Standart Giriş Saati", _txtCheckInTime);
        grpFin.AddItem("Standart Çıkış Saati", _txtCheckOutTime);
        grpFin.AddItem("Erken Giriş Ücreti (%)", _spnEarlyPct);
        grpFin.AddItem("Geç Çıkış Ücreti (%)", _spnLatePct);
        grpFin.AddItem("Son Yedekleme", _lblBackup);

        grpFin.Move(grpHotel, DevExpress.XtraLayout.Utils.InsertType.Right);
        tabGeneral.Controls.Add(lc);

        // Tab 2: Kullanıcı Yönetimi
        var tabUsers = new XtraTabPage { Text = "Kullanıcılar ve Yetkiler" };
        var uBar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42, Padding = new Padding(8, 6, 8, 4) };
        var btnAddUser = UiHelper.CreateToolbarButton("Yeni Kullanıcı", "add", UiTheme.Available, 125);
        btnAddUser.Click += async (s, e) => await AddUserAsync();
        var btnEditUser = UiHelper.CreateToolbarButton("Düzenle", "edit", UiTheme.Amber, 95);
        btnEditUser.Click += async (s, e) => await EditUserAsync();
        var btnDelUser = UiHelper.CreateToolbarButton("Sil", "delete", UiTheme.Occupied, 80);
        btnDelUser.Click += async (s, e) => await DeleteUserAsync();
        uBar.Controls.AddRange(new Control[] { btnAddUser, btnEditUser, btnDelUser });

        _grdUsers.MainView = _vwUsers;
        UiHelper.ConfigureStandardGrid(_grdUsers, _vwUsers, "Kullanicilar");
        tabUsers.Controls.Add(_grdUsers);
        tabUsers.Controls.Add(uBar);

        // Tab 3: Sistem İşlem Logları
        var tabLogs = new XtraTabPage { Text = "İşlem Kayıtları (Audit Log)" };
        _grdLogs.MainView = _vwLogs;
        UiHelper.ConfigureStandardGrid(_grdLogs, _vwLogs, "IslemKayitlari");
        tabLogs.Controls.Add(_grdLogs);

        _tabs.TabPages.AddRange(new[] { tabGeneral, tabUsers, tabLogs });

        var body = new PanelControl { Dock = DockStyle.Fill, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder, Padding = new Padding(12, 0, 12, 12) };
        body.Controls.Add(_tabs);

        Controls.Add(body);
        Controls.Add(header);

        Load += async (s, e) => await LoadDataAsync();
    }

    public async Task LoadDataAsync()
    {
        _setting = await _services.Settings.GetSettingsAsync();
        _txtName.Text = _setting.HotelName;
        _txtAddress.Text = _setting.Address;
        _txtPhone.Text = _setting.Phone;
        _txtEmail.Text = _setting.Email;
        _txtWebsite.Text = _setting.Website;
        _txtTaxOffice.Text = _setting.TaxOffice;
        _txtTaxNo.Text = _setting.TaxNumber;
        _spnVat.Value = _setting.DefaultVatRate;
        _spnMultiplier.Value = _setting.SeasonalMultiplier;
        _txtSeason.Text = _setting.SeasonName;
        _txtCheckInTime.Text = _setting.CheckInTime;
        _txtCheckOutTime.Text = _setting.CheckOutTime;
        _spnEarlyPct.Value = _setting.EarlyCheckInFeePercent;
        _spnLatePct.Value = _setting.LateCheckOutFeePercent;
        _lblBackup.Text = _setting.LastBackupAt.HasValue ? _setting.LastBackupAt.Value.ToString("dd.MM.yyyy HH:mm") : "Henüz yedek alınmadı";

        var users = await _services.Auth.GetAllUsersAsync();
        _grdUsers.DataSource = users;
        _vwUsers.PopulateColumns();
        foreach (var f in new[] { "Id", "PasswordHash", "Role" })
            if (_vwUsers.Columns[f] != null) _vwUsers.Columns[f].Visible = false;
        if (_vwUsers.Columns["Username"] != null) _vwUsers.Columns["Username"].Caption = "Kullanıcı Adı";
        if (_vwUsers.Columns["FullName"] != null) _vwUsers.Columns["FullName"].Caption = "Ad Soyad";
        if (_vwUsers.Columns["RoleDisplay"] != null) _vwUsers.Columns["RoleDisplay"].Caption = "Rol";
        if (_vwUsers.Columns["Email"] != null) _vwUsers.Columns["Email"].Caption = "E-posta";
        if (_vwUsers.Columns["Phone"] != null) _vwUsers.Columns["Phone"].Caption = "Telefon";
        if (_vwUsers.Columns["IsActive"] != null) _vwUsers.Columns["IsActive"].Caption = "Aktif";
        if (_vwUsers.Columns["LastLoginAt"] != null) { _vwUsers.Columns["LastLoginAt"].Caption = "Son Giriş"; UiHelper.SetDateFormat(_vwUsers.Columns["LastLoginAt"], true); }

        var logs = await _services.Settings.GetRecentLogsAsync();
        _grdLogs.DataSource = logs;
        _vwLogs.PopulateColumns();
        foreach (var f in new[] { "Id", "UserId" })
            if (_vwLogs.Columns[f] != null) _vwLogs.Columns[f].Visible = false;
        if (_vwLogs.Columns["CreatedAt"] != null) { _vwLogs.Columns["CreatedAt"].Caption = "Tarih / Saat"; UiHelper.SetDateFormat(_vwLogs.Columns["CreatedAt"], true); }
        if (_vwLogs.Columns["Username"] != null) _vwLogs.Columns["Username"].Caption = "Kullanıcı";
        if (_vwLogs.Columns["Module"] != null) _vwLogs.Columns["Module"].Caption = "Modül";
        if (_vwLogs.Columns["Action"] != null) _vwLogs.Columns["Action"].Caption = "İşlem";
        if (_vwLogs.Columns["Details"] != null) _vwLogs.Columns["Details"].Caption = "Detay";
    }

    private async Task SaveSettingsAsync()
    {
        _setting.HotelName = _txtName.Text;
        _setting.Address = _txtAddress.Text;
        _setting.Phone = _txtPhone.Text;
        _setting.Email = _txtEmail.Text;
        _setting.Website = _txtWebsite.Text;
        _setting.TaxOffice = _txtTaxOffice.Text;
        _setting.TaxNumber = _txtTaxNo.Text;
        _setting.DefaultVatRate = _spnVat.Value;
        _setting.SeasonalMultiplier = _spnMultiplier.Value;
        _setting.SeasonName = _txtSeason.Text;
        _setting.CheckInTime = _txtCheckInTime.Text;
        _setting.CheckOutTime = _txtCheckOutTime.Text;
        _setting.EarlyCheckInFeePercent = _spnEarlyPct.Value;
        _setting.LateCheckOutFeePercent = _spnLatePct.Value;

        var res = await _services.Settings.SaveSettingsAsync(_setting);
        if (!res.Success) UiHelper.ShowWarning(res.Message);
        else { UiHelper.ShowInfo(res.Message); await LoadDataAsync(); }
    }

    private async Task BackupAsync()
    {
        using var fbd = new FolderBrowserDialog { Description = "Veritabanı yedeğinin kaydedileceği klasörü seçiniz" };
        if (fbd.ShowDialog() != DialogResult.OK) return;
        var res = await _services.Settings.BackupDatabaseAsync(fbd.SelectedPath);
        if (!res.Success) UiHelper.ShowError(res.Message);
        else { UiHelper.ShowInfo(res.Message, "Yedekleme Başarılı"); await LoadDataAsync(); }
    }

    private async Task AddUserAsync()
    {
        using var frm = new UserEditForm(_services);
        if (frm.ShowDialog(this) == DialogResult.OK) await LoadDataAsync();
    }

    private async Task EditUserAsync()
    {
        if (_vwUsers.GetFocusedRow() is not User u) return;
        using var frm = new UserEditForm(_services, u);
        if (frm.ShowDialog(this) == DialogResult.OK) await LoadDataAsync();
    }

    private async Task DeleteUserAsync()
    {
        if (_vwUsers.GetFocusedRow() is not User u) return;
        if (!UiHelper.Confirm($"'{u.Username}' kullanıcısını silmek istediğinize emin misiniz?")) return;
        var res = await _services.Auth.DeleteUserAsync(u.Id);
        if (!res.Success) UiHelper.ShowWarning(res.Message); else await LoadDataAsync();
    }
}
