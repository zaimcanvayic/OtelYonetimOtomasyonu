using System.Drawing;
using DevExpress.XtraEditors;
using DevExpress.XtraLayout;
using OtelYonetim.Entities.DTOs;
using OtelYonetim.Entities.Enums;
using OtelYonetim.Entities.Models;
using OtelYonetim.Services;
using OtelYonetim.UI.Helpers;

namespace OtelYonetim.UI.Forms;

public class ReservationEditForm : XtraForm
{
    private readonly AppServices _services;
    private readonly Reservation _model;
    private readonly LookUpEdit _cmbGuest = new();
    private readonly LookUpEdit _cmbRoom = new();
    private readonly DateEdit _dtCheckIn = new();
    private readonly DateEdit _dtCheckOut = new();
    private readonly SpinEdit _spnAdults = new();
    private readonly SpinEdit _spnChildren = new();
    private readonly ComboBoxEdit _cmbBoard = new();
    private readonly ComboBoxEdit _cmbStatus = new();
    private readonly SpinEdit _spnPrePay = new();
    private readonly LabelControl _lblSummary = new();
    private readonly MemoEdit _txtNotes = new();
    private List<RoomListDto> _allRooms = new();
    private decimal _multiplier = 1.0m;

    public ReservationEditForm(AppServices services, Reservation? existing = null, int? defaultRoomId = null, DateTime? defaultCheckIn = null, DateTime? defaultCheckOut = null)
    {
        _services = services;
        _model = existing ?? new Reservation
        {
            RoomId = defaultRoomId ?? 0,
            CheckInDate = defaultCheckIn ?? DateTime.Today,
            CheckOutDate = defaultCheckOut ?? DateTime.Today.AddDays(2),
            Adults = 2,
            BoardType = BoardType.BedAndBreakfast,
            Status = ReservationStatus.Confirmed
        };

        Text = existing == null ? "Yeni Rezervasyon" : $"Rezervasyon Düzenle — {existing.ReservationCode}";
        ClientSize = new Size(540, 520);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        var lc = new LayoutControl { Dock = DockStyle.Fill };
        var root = lc.Root;
        root.Padding = new DevExpress.XtraLayout.Utils.Padding(14);

        _dtCheckIn.Properties.DisplayFormat.FormatString = "dd.MM.yyyy";
        _dtCheckIn.Properties.EditFormat.FormatString = "dd.MM.yyyy";
        _dtCheckOut.Properties.DisplayFormat.FormatString = "dd.MM.yyyy";
        _dtCheckOut.Properties.EditFormat.FormatString = "dd.MM.yyyy";

        _spnAdults.Properties.MinValue = 1; _spnAdults.Properties.MaxValue = 10; _spnAdults.Properties.IsFloatValue = false;
        _spnChildren.Properties.MinValue = 0; _spnChildren.Properties.MaxValue = 10; _spnChildren.Properties.IsFloatValue = false;
        _spnPrePay.Properties.MinValue = 0; _spnPrePay.Properties.MaxValue = 1_000_000; _spnPrePay.Properties.DisplayFormat.FormatString = "N2";

        foreach (BoardType bt in Enum.GetValues(typeof(BoardType))) _cmbBoard.Properties.Items.Add(bt.ToTurkish());
        _cmbBoard.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;

        foreach (ReservationStatus st in Enum.GetValues(typeof(ReservationStatus))) _cmbStatus.Properties.Items.Add(st.ToTurkish());
        _cmbStatus.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;

        _lblSummary.Appearance.Font = UiTheme.SubHeadingFont(10f);
        _lblSummary.Appearance.ForeColor = UiTheme.Primary;

        root.AddItem("Müşteri *", _cmbGuest);
        root.AddItem("Oda *", _cmbRoom);
        root.AddItem("Giriş Tarihi *", _dtCheckIn);
        root.AddItem("Çıkış Tarihi *", _dtCheckOut);
        root.AddItem("Yetişkin Sayısı *", _spnAdults);
        root.AddItem("Çocuk Sayısı", _spnChildren);
        root.AddItem("Pansiyon Tipi", _cmbBoard);
        root.AddItem("Durum", _cmbStatus);
        root.AddItem("Ön Ödeme (₺)", _spnPrePay);
        root.AddItem("Tahmini Tutar", _lblSummary);
        root.AddItem("Notlar", _txtNotes);

        var btnCheckAvail = new SimpleButton { Text = "Müsait Odaları Filtrele", Height = 32 };
        btnCheckAvail.Click += async (s, e) => await LoadAvailableRoomsAsync();
        var btnSave = new SimpleButton { Text = "Kaydet", Height = 36, Appearance = { BackColor = UiTheme.Primary, ForeColor = Color.White, Font = UiTheme.SubHeadingFont(9.5f) } };
        btnSave.LookAndFeel.UseDefaultLookAndFeel = false;
        btnSave.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        btnSave.Click += async (s, e) => await SaveAsync();
        var btnCancel = new SimpleButton { Text = "İptal", Height = 36 };
        btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

        var iAvail = root.AddItem("", btnCheckAvail); iAvail.TextVisible = false;
        var i1 = root.AddItem("", btnSave); i1.TextVisible = false;
        var i2 = root.AddItem("", btnCancel); i2.TextVisible = false;
        i2.Move(i1, DevExpress.XtraLayout.Utils.InsertType.Right);

        Controls.Add(lc);

        // Events for live price calculation
        _dtCheckIn.EditValueChanged += (s, e) => UpdateSummary();
        _dtCheckOut.EditValueChanged += (s, e) => UpdateSummary();
        _cmbRoom.EditValueChanged += (s, e) => UpdateSummary();
        _cmbBoard.SelectedIndexChanged += (s, e) => UpdateSummary();
        _spnAdults.EditValueChanged += (s, e) => UpdateSummary();
        _spnChildren.EditValueChanged += (s, e) => UpdateSummary();

        Load += async (s, e) => await LoadLookupsAsync();
    }

    private async Task LoadLookupsAsync()
    {
        var setting = await _services.Settings.GetSettingsAsync();
        _multiplier = setting.SeasonalMultiplier > 0 ? setting.SeasonalMultiplier : 1.0m;

        var guests = await _services.Guests.GetGuestsAsync();
        _cmbGuest.Properties.DataSource = guests;
        _cmbGuest.Properties.DisplayMember = "FullName";
        _cmbGuest.Properties.ValueMember = "Id";
        _cmbGuest.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo("FullName", "Ad Soyad"));
        _cmbGuest.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo("Phone", "Telefon"));
        _cmbGuest.Properties.SearchMode = DevExpress.XtraEditors.Controls.SearchMode.AutoFilter;

        _allRooms = await _services.Rooms.GetRoomsAsync();
        BindRooms(_allRooms);

        if (_model.GuestId > 0) _cmbGuest.EditValue = _model.GuestId;
        if (_model.RoomId > 0) _cmbRoom.EditValue = _model.RoomId;
        _dtCheckIn.DateTime = _model.CheckInDate;
        _dtCheckOut.DateTime = _model.CheckOutDate;
        _spnAdults.Value = _model.Adults;
        _spnChildren.Value = _model.Children;
        _cmbBoard.SelectedIndex = Math.Max(0, (int)_model.BoardType - 1);
        _cmbStatus.SelectedIndex = Math.Max(0, (int)_model.Status - 1);
        _spnPrePay.Value = _model.PrePayment;
        _txtNotes.Text = _model.Notes;
        UpdateSummary();
    }

    private void BindRooms(List<RoomListDto> rooms)
    {
        _cmbRoom.Properties.DataSource = rooms;
        _cmbRoom.Properties.DisplayMember = "RoomNumber";
        _cmbRoom.Properties.ValueMember = "Id";
        _cmbRoom.Properties.Columns.Clear();
        _cmbRoom.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo("RoomNumber", "Oda No"));
        _cmbRoom.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo("RoomTypeName", "Tip"));
        _cmbRoom.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo("Capacity", "Kap."));
        _cmbRoom.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo("NightlyPrice", "Fiyat"));
    }

    private async Task LoadAvailableRoomsAsync()
    {
        if (_dtCheckOut.DateTime.Date <= _dtCheckIn.DateTime.Date)
        {
            UiHelper.ShowWarning("Çıkış tarihi, giriş tarihinden sonra olmalıdır.");
            return;
        }
        var avail = await _services.Rooms.GetAvailableRoomsAsync(_dtCheckIn.DateTime, _dtCheckOut.DateTime, null, (int)_spnAdults.Value, _model.Id);
        BindRooms(avail);
        UiHelper.ShowInfo($"{avail.Count} adet müsait oda listelendi.");
    }

    private void UpdateSummary()
    {
        var nights = Math.Max(0, (_dtCheckOut.DateTime.Date - _dtCheckIn.DateTime.Date).Days);
        if (nights == 0 || _cmbRoom.EditValue is not int roomId)
        {
            _lblSummary.Text = "Tarih ve oda seçiniz";
            return;
        }
        var room = _allRooms.FirstOrDefault(r => r.Id == roomId);
        if (room == null) return;
        var board = (BoardType)(_cmbBoard.SelectedIndex + 1);
        var roomRate = Math.Round(room.NightlyPrice * _multiplier, 2);
        var boardRate = board.GetExtraPricePerPerson() * ((int)_spnAdults.Value + (int)_spnChildren.Value * 0.5m);
        var total = (roomRate + boardRate) * nights;
        _lblSummary.Text = $"{nights} gece × ({roomRate:N0} + {boardRate:N0}) = {total:N2} ₺";
    }

    private async Task SaveAsync()
    {
        if (_cmbGuest.EditValue is not int guestId) { UiHelper.ShowWarning("Lütfen bir müşteri seçiniz."); return; }
        if (_cmbRoom.EditValue is not int roomId) { UiHelper.ShowWarning("Lütfen bir oda seçiniz."); return; }

        _model.GuestId = guestId;
        _model.RoomId = roomId;
        _model.CheckInDate = _dtCheckIn.DateTime.Date;
        _model.CheckOutDate = _dtCheckOut.DateTime.Date;
        _model.Adults = (int)_spnAdults.Value;
        _model.Children = (int)_spnChildren.Value;
        _model.BoardType = (BoardType)(_cmbBoard.SelectedIndex + 1);
        _model.Status = (ReservationStatus)(_cmbStatus.SelectedIndex + 1);
        _model.PrePayment = _spnPrePay.Value;
        _model.RoomPricePerNight = 0; // force recompute from room/multiplier if changed
        _model.Notes = _txtNotes.Text;

        var res = await _services.Reservations.SaveReservationAsync(_model);
        if (!res.Success) { UiHelper.ShowWarning(res.Message); return; }
        DialogResult = DialogResult.OK;
        Close();
    }
}

public class RoomChangeForm : XtraForm
{
    private readonly AppServices _services;
    private readonly int _reservationId;
    private readonly LookUpEdit _cmbNewRoom = new();
    private readonly MemoEdit _txtReason = new();

    public RoomChangeForm(AppServices services, ReservationListDto res)
    {
        _services = services;
        _reservationId = res.Id;
        Text = $"Oda Değiştir — {res.ReservationCode} (Mevcut: {res.RoomNumber})";
        ClientSize = new Size(420, 240);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        var lc = new LayoutControl { Dock = DockStyle.Fill };
        var root = lc.Root;
        root.Padding = new DevExpress.XtraLayout.Utils.Padding(14);

        var info = new LabelControl { Text = $"Misafir: {res.GuestName}\nTarih: {res.CheckInDate:dd.MM.yyyy} - {res.CheckOutDate:dd.MM.yyyy}", Appearance = { Font = UiTheme.BodyFont(9.5f) } };
        root.AddItem("", info).TextVisible = false;
        root.AddItem("Yeni Oda *", _cmbNewRoom);
        root.AddItem("Değişim Nedeni", _txtReason);

        var btnOk = new SimpleButton { Text = "Odayı Değiştir", Height = 34, Appearance = { BackColor = UiTheme.Primary, ForeColor = Color.White, Font = UiTheme.SubHeadingFont(9.5f) } };
        btnOk.LookAndFeel.UseDefaultLookAndFeel = false;
        btnOk.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        btnOk.Click += async (s, e) =>
        {
            if (_cmbNewRoom.EditValue is not int rid) { UiHelper.ShowWarning("Yeni oda seçiniz."); return; }
            var r = await _services.FrontDesk.ChangeRoomAsync(_reservationId, rid, _txtReason.Text);
            if (!r.Success) { UiHelper.ShowWarning(r.Message); return; }
            UiHelper.ShowInfo(r.Message);
            DialogResult = DialogResult.OK;
            Close();
        };
        var btnCancel = new SimpleButton { Text = "İptal", Height = 34 };
        btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

        var i1 = root.AddItem("", btnOk); i1.TextVisible = false;
        var i2 = root.AddItem("", btnCancel); i2.TextVisible = false;
        i2.Move(i1, DevExpress.XtraLayout.Utils.InsertType.Right);

        Controls.Add(lc);
        Load += async (s, e) =>
        {
            var avail = await _services.Rooms.GetAvailableRoomsAsync(res.CheckInDate, res.CheckOutDate, null, null, res.Id);
            avail = avail.Where(a => a.Id != res.RoomId).ToList();
            _cmbNewRoom.Properties.DataSource = avail;
            _cmbNewRoom.Properties.DisplayMember = "RoomNumber";
            _cmbNewRoom.Properties.ValueMember = "Id";
            _cmbNewRoom.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo("RoomNumber", "Oda"));
            _cmbNewRoom.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo("RoomTypeName", "Tip"));
            _cmbNewRoom.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo("NightlyPrice", "Fiyat"));
        };
    }
}

public class CheckOutForm : XtraForm
{
    private readonly AppServices _services;
    private readonly FolioSummaryDto _summary;
    private readonly CheckEdit _chkLate = new() { Text = "Geç çıkış ücreti uygula" };
    private readonly SpinEdit _spnDiscount = new();
    private readonly SpinEdit _spnCollect = new();
    private readonly ComboBoxEdit _cmbMethod = new();
    private readonly MemoEdit _txtNote = new();
    private readonly LabelControl _lblBalance = new();

    public Invoice? CreatedInvoice { get; private set; }

    public CheckOutForm(AppServices services, FolioSummaryDto summary)
    {
        _services = services;
        _summary = summary;
        Text = $"Check-out ve Hesap Kesme — Oda {summary.RoomNumber} ({summary.GuestName})";
        ClientSize = new Size(470, 390);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        var lc = new LayoutControl { Dock = DockStyle.Fill };
        var root = lc.Root;
        root.Padding = new DevExpress.XtraLayout.Utils.Padding(14);

        var info = new LabelControl
        {
            Text = $"Rezervasyon: {summary.ReservationCode}\nToplam Borç: {summary.GrandTotal:N2} ₺   |   Ödenen: {summary.TotalPaid:N2} ₺",
            Appearance = { Font = UiTheme.SubHeadingFont(10f) }
        };
        _lblBalance.Text = $"Ödenecek Kalan Bakiye: {Math.Max(0, summary.Balance):N2} ₺";
        _lblBalance.Appearance.Font = UiTheme.HeadingFont(12f);
        _lblBalance.Appearance.ForeColor = summary.Balance > 0 ? UiTheme.Occupied : UiTheme.Available;

        _spnDiscount.Properties.MinValue = 0; _spnDiscount.Properties.MaxValue = 500_000; _spnDiscount.Properties.DisplayFormat.FormatString = "N2";
        _spnCollect.Properties.MinValue = 0; _spnCollect.Properties.MaxValue = 1_000_000; _spnCollect.Properties.DisplayFormat.FormatString = "N2";
        _spnCollect.Value = Math.Max(0, summary.Balance);

        foreach (PaymentMethod m in Enum.GetValues(typeof(PaymentMethod))) _cmbMethod.Properties.Items.Add(m.ToTurkish());
        _cmbMethod.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbMethod.SelectedIndex = 1; // Kart

        _spnDiscount.EditValueChanged += (s, e) =>
        {
            var remaining = Math.Max(0, _summary.Balance - _spnDiscount.Value);
            _spnCollect.Value = remaining;
            _lblBalance.Text = $"Ödenecek Kalan Bakiye: {remaining:N2} ₺";
        };

        root.AddItem("", info).TextVisible = false;
        root.AddItem("", _lblBalance).TextVisible = false;
        root.AddItem("", _chkLate).TextVisible = false;
        root.AddItem("İndirim (₺)", _spnDiscount);
        root.AddItem("Tahsil Edilecek (₺)", _spnCollect);
        root.AddItem("Ödeme Yöntemi", _cmbMethod);
        root.AddItem("Fatura Notu", _txtNote);

        var btnOk = new SimpleButton { Text = "Check-out & Fatura Kes", Height = 36, Appearance = { BackColor = UiTheme.Available, ForeColor = Color.White, Font = UiTheme.SubHeadingFont(9.5f) } };
        btnOk.LookAndFeel.UseDefaultLookAndFeel = false;
        btnOk.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        btnOk.Click += async (s, e) =>
        {
            var r = await _services.FrontDesk.CheckOutAsync(
                _summary.ReservationId,
                _chkLate.Checked,
                _spnDiscount.Value,
                _spnCollect.Value,
                (PaymentMethod)(_cmbMethod.SelectedIndex + 1),
                _txtNote.Text);
            if (!r.Success) { UiHelper.ShowWarning(r.Message); return; }
            CreatedInvoice = r.Data;
            UiHelper.ShowInfo(r.Message);
            DialogResult = DialogResult.OK;
            Close();
        };
        var btnCancel = new SimpleButton { Text = "İptal", Height = 36 };
        btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

        var i1 = root.AddItem("", btnOk); i1.TextVisible = false;
        var i2 = root.AddItem("", btnCancel); i2.TextVisible = false;
        i2.Move(i1, DevExpress.XtraLayout.Utils.InsertType.Right);

        Controls.Add(lc);
    }
}

public class ServiceDefinitionEditForm : XtraForm
{
    private readonly AppServices _services;
    private readonly ServiceDefinition _model;
    private readonly TextEdit _txtName = new();
    private readonly ComboBoxEdit _cmbCat = new();
    private readonly SpinEdit _spnPrice = new();
    private readonly SpinEdit _spnVat = new();
    private readonly TextEdit _txtUnit = new();
    private readonly MemoEdit _txtDesc = new();
    private readonly CheckEdit _chkActive = new() { Text = "Aktif hizmet", Checked = true };

    public ServiceDefinitionEditForm(AppServices services, ServiceDefinition? existing = null)
    {
        _services = services;
        _model = existing ?? new ServiceDefinition { Unit = "Adet", VatRate = 10m };
        Text = existing == null ? "Yeni Hizmet Tanımı" : $"Hizmet Düzenle — {existing.Name}";
        ClientSize = new Size(440, 350);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        var lc = new LayoutControl { Dock = DockStyle.Fill };
        var root = lc.Root;
        root.Padding = new DevExpress.XtraLayout.Utils.Padding(14);

        foreach (ServiceCategory c in Enum.GetValues(typeof(ServiceCategory))) _cmbCat.Properties.Items.Add(c.ToTurkish());
        _cmbCat.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _spnPrice.Properties.MinValue = 1; _spnPrice.Properties.MaxValue = 100_000; _spnPrice.Properties.DisplayFormat.FormatString = "N2";
        _spnVat.Properties.MinValue = 0; _spnVat.Properties.MaxValue = 100;

        root.AddItem("Hizmet Adı *", _txtName);
        root.AddItem("Kategori *", _cmbCat);
        root.AddItem("Birim Fiyat (₺) *", _spnPrice);
        root.AddItem("KDV % *", _spnVat);
        root.AddItem("Birim", _txtUnit);
        root.AddItem("Açıklama", _txtDesc);
        root.AddItem("", _chkActive).TextVisible = false;

        var btnSave = new SimpleButton { Text = "Kaydet", Height = 34, Appearance = { BackColor = UiTheme.Primary, ForeColor = Color.White, Font = UiTheme.SubHeadingFont(9.5f) } };
        btnSave.LookAndFeel.UseDefaultLookAndFeel = false;
        btnSave.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        btnSave.Click += async (s, e) =>
        {
            _model.Name = _txtName.Text;
            _model.Category = (ServiceCategory)(_cmbCat.SelectedIndex + 1);
            _model.UnitPrice = _spnPrice.Value;
            _model.VatRate = _spnVat.Value;
            _model.Unit = _txtUnit.Text;
            _model.Description = _txtDesc.Text;
            _model.IsActive = _chkActive.Checked;
            var r = await _services.Folio.SaveServiceDefinitionAsync(_model);
            if (!r.Success) { UiHelper.ShowWarning(r.Message); return; }
            DialogResult = DialogResult.OK;
            Close();
        };
        var btnCancel = new SimpleButton { Text = "İptal", Height = 34 };
        btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

        var i1 = root.AddItem("", btnSave); i1.TextVisible = false;
        var i2 = root.AddItem("", btnCancel); i2.TextVisible = false;
        i2.Move(i1, DevExpress.XtraLayout.Utils.InsertType.Right);

        Controls.Add(lc);

        _txtName.Text = _model.Name;
        _cmbCat.SelectedIndex = Math.Max(0, (int)_model.Category - 1);
        _spnPrice.Value = _model.UnitPrice > 0 ? _model.UnitPrice : 100m;
        _spnVat.Value = _model.VatRate;
        _txtUnit.Text = _model.Unit;
        _txtDesc.Text = _model.Description;
        _chkActive.Checked = _model.IsActive;
    }
}

public class FolioItemAddForm : XtraForm
{
    private readonly AppServices _services;
    private readonly int _reservationId;
    private readonly LookUpEdit _cmbSvc = new();
    private readonly TextEdit _txtDesc = new();
    private readonly SpinEdit _spnQty = new();
    private readonly SpinEdit _spnPrice = new();
    private readonly SpinEdit _spnVat = new();
    private List<ServiceDefinition> _servicesList = new();

    public FolioItemAddForm(AppServices services, int reservationId, string captionInfo)
    {
        _services = services;
        _reservationId = reservationId;
        Text = $"Folyo Harcaması Ekle — {captionInfo}";
        ClientSize = new Size(440, 290);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        var lc = new LayoutControl { Dock = DockStyle.Fill };
        var root = lc.Root;
        root.Padding = new DevExpress.XtraLayout.Utils.Padding(14);

        _cmbSvc.Properties.NullText = "Hizmet seçiniz (opsiyonel)";
        _spnQty.Properties.MinValue = 0.5m; _spnQty.Properties.MaxValue = 1000; _spnQty.Value = 1;
        _spnPrice.Properties.MinValue = 1; _spnPrice.Properties.MaxValue = 500_000; _spnPrice.Properties.DisplayFormat.FormatString = "N2";
        _spnVat.Properties.MinValue = 0; _spnVat.Properties.MaxValue = 100; _spnVat.Value = 10;

        _cmbSvc.EditValueChanged += (s, e) =>
        {
            if (_cmbSvc.EditValue is int sid)
            {
                var def = _servicesList.FirstOrDefault(x => x.Id == sid);
                if (def != null)
                {
                    _txtDesc.Text = def.Name;
                    _spnPrice.Value = def.UnitPrice;
                    _spnVat.Value = def.VatRate;
                }
            }
        };

        root.AddItem("Tanımlı Hizmet", _cmbSvc);
        root.AddItem("Açıklama *", _txtDesc);
        root.AddItem("Miktar *", _spnQty);
        root.AddItem("Birim Fiyat (₺) *", _spnPrice);
        root.AddItem("KDV %", _spnVat);

        var btnSave = new SimpleButton { Text = "Harcamayı Ekle", Height = 34, Appearance = { BackColor = UiTheme.Primary, ForeColor = Color.White, Font = UiTheme.SubHeadingFont(9.5f) } };
        btnSave.LookAndFeel.UseDefaultLookAndFeel = false;
        btnSave.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        btnSave.Click += async (s, e) =>
        {
            int? sid = _cmbSvc.EditValue is int id ? id : null;
            var r = await _services.Folio.AddFolioItemAsync(_reservationId, sid, FolioItemType.ExtraService, _txtDesc.Text, _spnQty.Value, _spnPrice.Value, _spnVat.Value);
            if (!r.Success) { UiHelper.ShowWarning(r.Message); return; }
            DialogResult = DialogResult.OK;
            Close();
        };
        var btnCancel = new SimpleButton { Text = "İptal", Height = 34 };
        btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

        var i1 = root.AddItem("", btnSave); i1.TextVisible = false;
        var i2 = root.AddItem("", btnCancel); i2.TextVisible = false;
        i2.Move(i1, DevExpress.XtraLayout.Utils.InsertType.Right);

        Controls.Add(lc);
        Load += async (s, e) =>
        {
            _servicesList = await _services.Folio.GetServiceDefinitionsAsync(onlyActive: true);
            _cmbSvc.Properties.DataSource = _servicesList;
            _cmbSvc.Properties.DisplayMember = "Name";
            _cmbSvc.Properties.ValueMember = "Id";
            _cmbSvc.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo("Name", "Hizmet"));
            _cmbSvc.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo("UnitPrice", "Fiyat"));
        };
    }
}

public class PaymentAddForm : XtraForm
{
    private readonly AppServices _services;
    private readonly LookUpEdit _cmbRes = new();
    private readonly SpinEdit _spnAmount = new();
    private readonly ComboBoxEdit _cmbMethod = new();
    private readonly ComboBoxEdit _cmbType = new();
    private readonly TextEdit _txtRef = new();
    private readonly MemoEdit _txtDesc = new();
    private readonly int? _fixedReservationId;

    public PaymentAddForm(AppServices services, int? fixedReservationId = null, decimal suggestedAmount = 0)
    {
        _services = services;
        _fixedReservationId = fixedReservationId;
        Text = "Yeni Ödeme Tahsilatı";
        ClientSize = new Size(450, 320);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        var lc = new LayoutControl { Dock = DockStyle.Fill };
        var root = lc.Root;
        root.Padding = new DevExpress.XtraLayout.Utils.Padding(14);

        _spnAmount.Properties.MinValue = 1; _spnAmount.Properties.MaxValue = 1_000_000;
        _spnAmount.Properties.DisplayFormat.FormatString = "N2";
        _spnAmount.Value = suggestedAmount > 0 ? suggestedAmount : 1000m;

        foreach (PaymentMethod m in Enum.GetValues(typeof(PaymentMethod))) _cmbMethod.Properties.Items.Add(m.ToTurkish());
        _cmbMethod.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbMethod.SelectedIndex = 1;

        foreach (PaymentType t in Enum.GetValues(typeof(PaymentType))) _cmbType.Properties.Items.Add(t.ToTurkish());
        _cmbType.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbType.SelectedIndex = 1;

        root.AddItem("Rezervasyon *", _cmbRes);
        root.AddItem("Tutar (₺) *", _spnAmount);
        root.AddItem("Ödeme Yöntemi *", _cmbMethod);
        root.AddItem("Ödeme Türü *", _cmbType);
        root.AddItem("Referans / Dekont No", _txtRef);
        root.AddItem("Açıklama", _txtDesc);

        var btnSave = new SimpleButton { Text = "Ödemeyi Kaydet", Height = 34, Appearance = { BackColor = UiTheme.Available, ForeColor = Color.White, Font = UiTheme.SubHeadingFont(9.5f) } };
        btnSave.LookAndFeel.UseDefaultLookAndFeel = false;
        btnSave.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        btnSave.Click += async (s, e) =>
        {
            if (_cmbRes.EditValue is not int rid) { UiHelper.ShowWarning("Lütfen bir rezervasyon seçiniz."); return; }
            var r = await _services.Payments.AddPaymentAsync(
                rid, _spnAmount.Value,
                (PaymentMethod)(_cmbMethod.SelectedIndex + 1),
                (PaymentType)(_cmbType.SelectedIndex + 1),
                _txtRef.Text, _txtDesc.Text);
            if (!r.Success) { UiHelper.ShowWarning(r.Message); return; }
            UiHelper.ShowInfo(r.Message);
            DialogResult = DialogResult.OK;
            Close();
        };
        var btnCancel = new SimpleButton { Text = "İptal", Height = 34 };
        btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

        var i1 = root.AddItem("", btnSave); i1.TextVisible = false;
        var i2 = root.AddItem("", btnCancel); i2.TextVisible = false;
        i2.Move(i1, DevExpress.XtraLayout.Utils.InsertType.Right);

        Controls.Add(lc);
        Load += async (s, e) =>
        {
            var list = await _services.Reservations.GetReservationsAsync();
            list = list.Where(x => x.Status is not ReservationStatus.Cancelled and not ReservationStatus.NoShow).ToList();
            _cmbRes.Properties.DataSource = list;
            _cmbRes.Properties.DisplayMember = "ReservationCode";
            _cmbRes.Properties.ValueMember = "Id";
            _cmbRes.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo("ReservationCode", "Kod"));
            _cmbRes.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo("GuestName", "Misafir"));
            _cmbRes.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo("RoomNumber", "Oda"));
            _cmbRes.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo("Balance", "Kalan"));
            if (_fixedReservationId.HasValue)
            {
                _cmbRes.EditValue = _fixedReservationId.Value;
                _cmbRes.Enabled = false;
            }
        };
    }
}
