using System.Drawing;
using DevExpress.XtraEditors;
using DevExpress.XtraLayout;
using OtelYonetim.Entities.Enums;
using OtelYonetim.Entities.Models;
using OtelYonetim.Services;
using OtelYonetim.UI.Helpers;

namespace OtelYonetim.UI.Forms;

public class RoomTypeEditForm : XtraForm
{
    private readonly AppServices _services;
    private readonly RoomType _model;
    private readonly TextEdit _txtName = new();
    private readonly TextEdit _txtCode = new();
    private readonly SpinEdit _spnPrice = new();
    private readonly SpinEdit _spnCap = new();
    private readonly SpinEdit _spnArea = new();
    private readonly TextEdit _txtBed = new();
    private readonly TextEdit _txtAmenities = new();
    private readonly ColorPickEdit _clrPick = new();
    private readonly MemoEdit _txtDesc = new();

    public RoomTypeEditForm(AppServices services, RoomType? existing = null)
    {
        _services = services;
        _model = existing ?? new RoomType();
        Text = existing == null ? "Yeni Oda Tipi" : $"Oda Tipi Düzenle — {existing.Name}";
        ClientSize = new Size(480, 440);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        var lc = new LayoutControl { Dock = DockStyle.Fill };
        var root = lc.Root;
        root.Padding = new DevExpress.XtraLayout.Utils.Padding(14);

        _spnPrice.Properties.MinValue = 100;
        _spnPrice.Properties.MaxValue = 1_000_000;
        _spnPrice.Properties.DisplayFormat.FormatString = "N2";
        _spnPrice.Properties.EditFormat.FormatString = "N2";
        _spnCap.Properties.MinValue = 1;
        _spnCap.Properties.MaxValue = 12;
        _spnCap.Properties.IsFloatValue = false;
        _spnArea.Properties.MinValue = 10;
        _spnArea.Properties.MaxValue = 500;
        _spnArea.Properties.IsFloatValue = false;

        root.AddItem("Oda Tipi Adı *", _txtName);
        root.AddItem("Kodu *", _txtCode);
        root.AddItem("Taban Fiyat (₺) *", _spnPrice);
        root.AddItem("Varsayılan Kapasite *", _spnCap);
        root.AddItem("Alan (m²)", _spnArea);
        root.AddItem("Yatak Bilgisi", _txtBed);
        root.AddItem("Renk", _clrPick);
        root.AddItem("Olanaklar", _txtAmenities);
        root.AddItem("Açıklama", _txtDesc);

        var btnSave = new SimpleButton { Text = "Kaydet", Height = 34, Appearance = { BackColor = UiTheme.Primary, ForeColor = Color.White, Font = UiTheme.SubHeadingFont(9.5f) } };
        btnSave.LookAndFeel.UseDefaultLookAndFeel = false;
        btnSave.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        btnSave.Click += async (s, e) => await SaveAsync();
        var btnCancel = new SimpleButton { Text = "İptal", Height = 34 };
        btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

        var btnGroup = root.AddGroup();
        btnGroup.GroupBordersVisible = false;
        btnGroup.LayoutMode = DevExpress.XtraLayout.Utils.LayoutMode.Table;
        var itemSave = btnGroup.AddItem("", btnSave);
        itemSave.TextVisible = false;
        var itemCancel = btnGroup.AddItem("", btnCancel);
        itemCancel.TextVisible = false;
        itemCancel.Move(itemSave, DevExpress.XtraLayout.Utils.InsertType.Right);

        Controls.Add(lc);

        // Fill
        _txtName.Text = _model.Name;
        _txtCode.Text = _model.Code;
        _spnPrice.Value = _model.BasePrice > 0 ? _model.BasePrice : 2000m;
        _spnCap.Value = _model.DefaultCapacity > 0 ? _model.DefaultCapacity : 2;
        _spnArea.Value = _model.AreaSqm > 0 ? _model.AreaSqm : 25;
        _txtBed.Text = _model.BedInfo;
        _txtAmenities.Text = _model.Amenities;
        _txtDesc.Text = _model.Description;
        try { _clrPick.Color = ColorTranslator.FromHtml(_model.ColorHex); } catch { _clrPick.Color = UiTheme.Primary; }
    }

    private async Task SaveAsync()
    {
        _model.Name = _txtName.Text;
        _model.Code = _txtCode.Text;
        _model.BasePrice = _spnPrice.Value;
        _model.DefaultCapacity = (int)_spnCap.Value;
        _model.AreaSqm = (int)_spnArea.Value;
        _model.BedInfo = _txtBed.Text;
        _model.Amenities = _txtAmenities.Text;
        _model.Description = _txtDesc.Text;
        _model.ColorHex = ColorTranslator.ToHtml(_clrPick.Color);

        var res = await _services.Rooms.SaveRoomTypeAsync(_model);
        if (!res.Success) { UiHelper.ShowWarning(res.Message); return; }
        DialogResult = DialogResult.OK;
        Close();
    }
}

public class RoomEditForm : XtraForm
{
    private readonly AppServices _services;
    private readonly Room _model;
    private readonly TextEdit _txtNo = new();
    private readonly SpinEdit _spnFloor = new();
    private readonly LookUpEdit _cmbType = new();
    private readonly SpinEdit _spnCap = new();
    private readonly SpinEdit _spnPrice = new();
    private readonly ComboBoxEdit _cmbStatus = new();
    private readonly TextEdit _txtFeatures = new();
    private readonly MemoEdit _txtNotes = new();
    private readonly CheckEdit _chkActive = new() { Text = "Aktif oda", Checked = true };

    public RoomEditForm(AppServices services, List<RoomType> types, Room? existing = null)
    {
        _services = services;
        _model = existing ?? new Room();
        Text = existing == null ? "Yeni Oda Ekle" : $"Oda Düzenle — {existing.RoomNumber}";
        ClientSize = new Size(460, 410);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        var lc = new LayoutControl { Dock = DockStyle.Fill };
        var root = lc.Root;
        root.Padding = new DevExpress.XtraLayout.Utils.Padding(14);

        _cmbType.Properties.DataSource = types;
        _cmbType.Properties.DisplayMember = "Name";
        _cmbType.Properties.ValueMember = "Id";
        _cmbType.Properties.NullText = "Oda tipi seçiniz";
        _cmbType.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo("Name", "Oda Tipi"));
        _cmbType.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo("BasePrice", "Taban Fiyat"));
        _cmbType.EditValueChanged += (s, e) =>
        {
            if (_model.Id == 0 && _cmbType.EditValue is int typeId)
            {
                var rt = types.FirstOrDefault(t => t.Id == typeId);
                if (rt != null)
                {
                    _spnCap.Value = rt.DefaultCapacity;
                    _spnPrice.Value = rt.BasePrice;
                    _txtFeatures.Text = rt.Amenities;
                }
            }
        };

        _spnFloor.Properties.MinValue = 1;
        _spnFloor.Properties.MaxValue = 30;
        _spnFloor.Properties.IsFloatValue = false;
        _spnCap.Properties.MinValue = 1;
        _spnCap.Properties.MaxValue = 12;
        _spnCap.Properties.IsFloatValue = false;
        _spnPrice.Properties.MinValue = 100;
        _spnPrice.Properties.MaxValue = 1_000_000;
        _spnPrice.Properties.DisplayFormat.FormatString = "N2";

        foreach (RoomStatus st in Enum.GetValues(typeof(RoomStatus)))
            _cmbStatus.Properties.Items.Add(st.ToTurkish());
        _cmbStatus.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;

        root.AddItem("Oda Numarası *", _txtNo);
        root.AddItem("Kat *", _spnFloor);
        root.AddItem("Oda Tipi *", _cmbType);
        root.AddItem("Kapasite *", _spnCap);
        root.AddItem("Gecelik Fiyat (₺) *", _spnPrice);
        root.AddItem("Durum", _cmbStatus);
        root.AddItem("Özellikler", _txtFeatures);
        root.AddItem("Notlar", _txtNotes);
        root.AddItem("", _chkActive).TextVisible = false;

        var btnSave = new SimpleButton { Text = "Kaydet", Height = 34, Appearance = { BackColor = UiTheme.Primary, ForeColor = Color.White, Font = UiTheme.SubHeadingFont(9.5f) } };
        btnSave.LookAndFeel.UseDefaultLookAndFeel = false;
        btnSave.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        btnSave.Click += async (s, e) => await SaveAsync();
        var btnCancel = new SimpleButton { Text = "İptal", Height = 34 };
        btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

        var btnSaveItem = root.AddItem("", btnSave); btnSaveItem.TextVisible = false;
        var btnCancelItem = root.AddItem("", btnCancel); btnCancelItem.TextVisible = false;
        btnCancelItem.Move(btnSaveItem, DevExpress.XtraLayout.Utils.InsertType.Right);

        Controls.Add(lc);

        _txtNo.Text = _model.RoomNumber;
        _spnFloor.Value = _model.Floor > 0 ? _model.Floor : 1;
        _cmbType.EditValue = _model.RoomTypeId > 0 ? _model.RoomTypeId : types.FirstOrDefault()?.Id;
        _spnCap.Value = _model.Capacity > 0 ? _model.Capacity : 2;
        _spnPrice.Value = _model.NightlyPrice > 0 ? _model.NightlyPrice : 2000m;
        _cmbStatus.SelectedIndex = Math.Max(0, (int)_model.Status - 1);
        _txtFeatures.Text = _model.Features;
        _txtNotes.Text = _model.Notes;
        _chkActive.Checked = _model.IsActive;
    }

    private async Task SaveAsync()
    {
        if (_cmbType.EditValue is not int typeId)
        {
            UiHelper.ShowWarning("Lütfen bir oda tipi seçiniz.");
            return;
        }
        _model.RoomNumber = _txtNo.Text;
        _model.Floor = (int)_spnFloor.Value;
        _model.RoomTypeId = typeId;
        _model.Capacity = (int)_spnCap.Value;
        _model.NightlyPrice = _spnPrice.Value;
        _model.Status = (RoomStatus)(_cmbStatus.SelectedIndex + 1);
        _model.Features = _txtFeatures.Text;
        _model.Notes = _txtNotes.Text;
        _model.IsActive = _chkActive.Checked;

        var res = await _services.Rooms.SaveRoomAsync(_model);
        if (!res.Success) { UiHelper.ShowWarning(res.Message); return; }
        DialogResult = DialogResult.OK;
        Close();
    }
}

public class GuestEditForm : XtraForm
{
    private readonly AppServices _services;
    private readonly Guest _model;
    private readonly TextEdit _txtFirst = new();
    private readonly TextEdit _txtLast = new();
    private readonly TextEdit _txtNat = new();
    private readonly TextEdit _txtIdNo = new();
    private readonly TextEdit _txtPhone = new();
    private readonly TextEdit _txtEmail = new();
    private readonly TextEdit _txtCity = new();
    private readonly DateEdit _dtBirth = new();
    private readonly MemoEdit _txtAddr = new();
    private readonly MemoEdit _txtNotes = new();
    private readonly CheckEdit _chkVip = new() { Text = "VIP Misafir" };

    public Guest? SavedGuest { get; private set; }

    public GuestEditForm(AppServices services, Guest? existing = null)
    {
        _services = services;
        _model = existing ?? new Guest { Nationality = "T.C." };
        Text = existing == null ? "Yeni Müşteri Kaydı" : $"Müşteri Düzenle — {existing.FullName}";
        ClientSize = new Size(490, 480);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        var lc = new LayoutControl { Dock = DockStyle.Fill };
        var root = lc.Root;
        root.Padding = new DevExpress.XtraLayout.Utils.Padding(14);

        _dtBirth.Properties.DisplayFormat.FormatString = "dd.MM.yyyy";
        _dtBirth.Properties.EditFormat.FormatString = "dd.MM.yyyy";
        _dtBirth.Properties.NullText = "Seçiniz (opsiyonel)";

        root.AddItem("Ad *", _txtFirst);
        root.AddItem("Soyad *", _txtLast);
        root.AddItem("Uyruk", _txtNat);
        root.AddItem("T.C. Kimlik / Pasaport *", _txtIdNo);
        root.AddItem("Telefon *", _txtPhone);
        root.AddItem("E-posta", _txtEmail);
        root.AddItem("Şehir", _txtCity);
        root.AddItem("Doğum Tarihi", _dtBirth);
        root.AddItem("Adres", _txtAddr);
        root.AddItem("Notlar", _txtNotes);
        root.AddItem("", _chkVip).TextVisible = false;

        var btnSave = new SimpleButton { Text = "Kaydet", Height = 34, Appearance = { BackColor = UiTheme.Primary, ForeColor = Color.White, Font = UiTheme.SubHeadingFont(9.5f) } };
        btnSave.LookAndFeel.UseDefaultLookAndFeel = false;
        btnSave.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        btnSave.Click += async (s, e) => await SaveAsync();
        var btnCancel = new SimpleButton { Text = "İptal", Height = 34 };
        btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

        var i1 = root.AddItem("", btnSave); i1.TextVisible = false;
        var i2 = root.AddItem("", btnCancel); i2.TextVisible = false;
        i2.Move(i1, DevExpress.XtraLayout.Utils.InsertType.Right);

        Controls.Add(lc);

        _txtFirst.Text = _model.FirstName;
        _txtLast.Text = _model.LastName;
        _txtNat.Text = _model.Nationality;
        _txtIdNo.Text = _model.IdentityNumber;
        _txtPhone.Text = _model.Phone;
        _txtEmail.Text = _model.Email;
        _txtCity.Text = _model.City;
        if (_model.BirthDate.HasValue) _dtBirth.DateTime = _model.BirthDate.Value;
        _txtAddr.Text = _model.Address;
        _txtNotes.Text = _model.Notes;
        _chkVip.Checked = _model.IsVip;
    }

    private async Task SaveAsync()
    {
        _model.FirstName = _txtFirst.Text;
        _model.LastName = _txtLast.Text;
        _model.Nationality = string.IsNullOrWhiteSpace(_txtNat.Text) ? "T.C." : _txtNat.Text.Trim();
        _model.IdentityNumber = _txtIdNo.Text;
        _model.Phone = _txtPhone.Text;
        _model.Email = _txtEmail.Text;
        _model.City = _txtCity.Text;
        _model.BirthDate = _dtBirth.EditValue is DateTime dt ? dt : null;
        _model.Address = _txtAddr.Text;
        _model.Notes = _txtNotes.Text;
        _model.IsVip = _chkVip.Checked;

        var res = await _services.Guests.SaveGuestAsync(_model);
        if (!res.Success) { UiHelper.ShowWarning(res.Message); return; }
        SavedGuest = res.Data;
        DialogResult = DialogResult.OK;
        Close();
    }
}

public class UserEditForm : XtraForm
{
    private readonly AppServices _services;
    private readonly User _model;
    private readonly TextEdit _txtUsername = new();
    private readonly TextEdit _txtFullName = new();
    private readonly TextEdit _txtPassword = new();
    private readonly ComboBoxEdit _cmbRole = new();
    private readonly TextEdit _txtEmail = new();
    private readonly TextEdit _txtPhone = new();
    private readonly CheckEdit _chkActive = new() { Text = "Aktif kullanıcı", Checked = true };

    public UserEditForm(AppServices services, User? existing = null)
    {
        _services = services;
        _model = existing ?? new User();
        Text = existing == null ? "Yeni Kullanıcı" : $"Kullanıcı Düzenle — {existing.Username}";
        ClientSize = new Size(440, 340);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        var lc = new LayoutControl { Dock = DockStyle.Fill };
        var root = lc.Root;
        root.Padding = new DevExpress.XtraLayout.Utils.Padding(14);

        _txtPassword.Properties.PasswordChar = '●';
        _txtPassword.Properties.NullValuePrompt = existing == null ? "En az 4 karakter" : "Değiştirmek için giriniz (opsiyonel)";
        foreach (UserRole r in Enum.GetValues(typeof(UserRole)))
            _cmbRole.Properties.Items.Add(r.ToTurkish());
        _cmbRole.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;

        root.AddItem("Kullanıcı Adı *", _txtUsername);
        root.AddItem("Ad Soyad *", _txtFullName);
        root.AddItem("Şifre", _txtPassword);
        root.AddItem("Rol *", _cmbRole);
        root.AddItem("E-posta", _txtEmail);
        root.AddItem("Telefon", _txtPhone);
        root.AddItem("", _chkActive).TextVisible = false;

        var btnSave = new SimpleButton { Text = "Kaydet", Height = 34, Appearance = { BackColor = UiTheme.Primary, ForeColor = Color.White, Font = UiTheme.SubHeadingFont(9.5f) } };
        btnSave.LookAndFeel.UseDefaultLookAndFeel = false;
        btnSave.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        btnSave.Click += async (s, e) => await SaveAsync();
        var btnCancel = new SimpleButton { Text = "İptal", Height = 34 };
        btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

        var i1 = root.AddItem("", btnSave); i1.TextVisible = false;
        var i2 = root.AddItem("", btnCancel); i2.TextVisible = false;
        i2.Move(i1, DevExpress.XtraLayout.Utils.InsertType.Right);

        Controls.Add(lc);

        _txtUsername.Text = _model.Username;
        _txtFullName.Text = _model.FullName;
        _cmbRole.SelectedIndex = Math.Max(0, (int)_model.Role - 1);
        _txtEmail.Text = _model.Email;
        _txtPhone.Text = _model.Phone;
        _chkActive.Checked = _model.IsActive;
    }

    private async Task SaveAsync()
    {
        _model.Username = _txtUsername.Text;
        _model.FullName = _txtFullName.Text;
        _model.Role = (UserRole)(_cmbRole.SelectedIndex + 1);
        _model.Email = _txtEmail.Text;
        _model.Phone = _txtPhone.Text;
        _model.IsActive = _chkActive.Checked;

        var res = await _services.Auth.SaveUserAsync(_model, string.IsNullOrWhiteSpace(_txtPassword.Text) ? null : _txtPassword.Text);
        if (!res.Success) { UiHelper.ShowWarning(res.Message); return; }
        DialogResult = DialogResult.OK;
        Close();
    }
}
