using System.Drawing;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraScheduler;
using DevExpress.XtraTab;
using OtelYonetim.Entities.DTOs;
using OtelYonetim.Entities.Enums;
using OtelYonetim.Services;
using OtelYonetim.UI.Forms;
using OtelYonetim.UI.Helpers;

namespace OtelYonetim.UI.Controls;

public class ReservationsControl : XtraUserControl
{
    private readonly AppServices _services;
    private readonly XtraTabControl _tabs = new() { Dock = DockStyle.Fill };
    private readonly SchedulerControl _scheduler = new() { Dock = DockStyle.Fill };
    private readonly SchedulerDataStorage _storage = new();
    private readonly GridControl _grdList = new() { Dock = DockStyle.Fill };
    private readonly GridView _vwList = new();
    private readonly DateEdit _dtSearchIn = new();
    private readonly DateEdit _dtSearchOut = new();
    private List<ReservationListDto> _reservations = new();
    private bool _loading;

    public ReservationsControl(AppServices services)
    {
        _services = services;
        Dock = DockStyle.Fill;

        var header = UiHelper.CreateModuleHeader(
            "Rezervasyon Yönetimi",
            "Oda bazlı zaman çizelgesi (Timeline), tarih çakışma kontrolü ve müsait oda sorgulama",
            "calendar",
            UiTheme.Primary,
            out var actions);

        var btnRefresh = UiHelper.CreateToolbarButton("Yenile", "refresh", UiTheme.Primary, 90);
        btnRefresh.Click += async (s, e) => await LoadDataAsync();
        var btnExcel = UiHelper.CreateToolbarButton("Excel", "excel", UiTheme.Available, 85);
        btnExcel.Click += (s, e) => UiHelper.ExportGridToExcel(_grdList, "Rezervasyonlar");
        var btnNoShow = UiHelper.CreateToolbarButton("No-Show", "cancel", UiTheme.Purple, 95);
        btnNoShow.Click += async (s, e) => await CancelSelectedAsync(isNoShow: true);
        var btnCancel = UiHelper.CreateToolbarButton("İptal Et", "cancel", UiTheme.Occupied, 90);
        btnCancel.Click += async (s, e) => await CancelSelectedAsync(isNoShow: false);
        var btnCheckIn = UiHelper.CreateToolbarButton("Check-in", "frontdesk", UiTheme.Available, 95);
        btnCheckIn.Click += async (s, e) => await QuickCheckInAsync();
        var btnEdit = UiHelper.CreateToolbarButton("Düzenle", "edit", UiTheme.Amber, 90);
        btnEdit.Click += async (s, e) => await EditSelectedAsync();
        var btnAdd = UiHelper.CreateToolbarButton("Yeni Rez.", "add", UiTheme.Available, 105);
        btnAdd.Click += async (s, e) => await AddNewAsync();

        actions.Controls.AddRange(new Control[] { btnRefresh, btnExcel, btnNoShow, btnCancel, btnCheckIn, btnEdit, btnAdd });

        // Müsait oda hızlı sorgu şeridi
        var filterBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 40,
            Padding = new Padding(14, 6, 14, 4),
            FlowDirection = FlowDirection.LeftToRight
        };
        _dtSearchIn.DateTime = DateTime.Today;
        _dtSearchIn.Width = 115;
        _dtSearchIn.Properties.DisplayFormat.FormatString = "dd.MM.yyyy";
        _dtSearchOut.DateTime = DateTime.Today.AddDays(2);
        _dtSearchOut.Width = 115;
        _dtSearchOut.Properties.DisplayFormat.FormatString = "dd.MM.yyyy";

        var btnFindAvail = new SimpleButton { Text = "Müsait Odaları Sorgula", Width = 155, Height = 26 };
        btnFindAvail.ImageOptions.SvgImage = SvgIconHelper.Get("search", "#2563EB");
        btnFindAvail.Click += async (s, e) => await ShowAvailableRoomsDialogAsync();

        filterBar.Controls.Add(new LabelControl { Text = "Giriş:", Margin = new Padding(0, 5, 4, 0) });
        filterBar.Controls.Add(_dtSearchIn);
        filterBar.Controls.Add(new LabelControl { Text = "  Çıkış:", Margin = new Padding(6, 5, 4, 0) });
        filterBar.Controls.Add(_dtSearchOut);
        filterBar.Controls.Add(btnFindAvail);

        // Scheduler ayarı
        ConfigureScheduler();
        var tabTimeline = new XtraTabPage { Text = "Zaman Çizelgesi (Scheduler Timeline)" };
        tabTimeline.Controls.Add(_scheduler);

        // Grid ayarı
        var tabList = new XtraTabPage { Text = "Rezervasyon Listesi (Tablo)" };
        _grdList.MainView = _vwList;
        UiHelper.ConfigureStandardGrid(_grdList, _vwList, "Rezervasyonlar");
        UiHelper.AttachStatusBadge(_vwList, "StatusDisplay", UiHelper.GetStatusBadgeColors);
        _vwList.DoubleClick += async (s, e) => await EditSelectedAsync();
        tabList.Controls.Add(_grdList);

        _tabs.TabPages.Add(tabTimeline);
        _tabs.TabPages.Add(tabList);

        var body = new PanelControl
        {
            Dock = DockStyle.Fill,
            BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder,
            Padding = new Padding(12, 0, 12, 12)
        };
        body.Controls.Add(_tabs);
        body.Controls.Add(filterBar);

        Controls.Add(body);
        Controls.Add(header);

        Load += async (s, e) => await LoadDataAsync();
    }

    private void ConfigureScheduler()
    {
        _scheduler.DataStorage = _storage;
        _scheduler.ActiveViewType = SchedulerViewType.Timeline;
        _scheduler.GroupType = SchedulerGroupType.Resource;
        _scheduler.Start = DateTime.Today.AddDays(-3);

        _scheduler.TimelineView.Scales.Clear();
        _scheduler.TimelineView.Scales.Add(new TimeScaleMonth());
        _scheduler.TimelineView.Scales.Add(new TimeScaleDay());
        _scheduler.TimelineView.ResourcesPerPage = 12;
        _scheduler.TimelineView.CellsAutoHeightOptions.Enabled = false;
        _scheduler.TimelineView.TimelineScrollBarVisible = true;
        _scheduler.TimelineView.AppointmentDisplayOptions.StartTimeVisibility = AppointmentTimeVisibility.Never;
        _scheduler.TimelineView.AppointmentDisplayOptions.EndTimeVisibility = AppointmentTimeVisibility.Never;
        _scheduler.TimelineView.AppointmentDisplayOptions.StatusDisplayType = AppointmentStatusDisplayType.Bounds;

        _scheduler.OptionsCustomization.AllowAppointmentCreate = UsedAppointmentType.Custom;
        _scheduler.OptionsCustomization.AllowAppointmentEdit = UsedAppointmentType.Custom;
        _scheduler.OptionsCustomization.AllowAppointmentDelete = UsedAppointmentType.None;
        _scheduler.OptionsCustomization.AllowAppointmentDrag = UsedAppointmentType.All;
        _scheduler.OptionsCustomization.AllowAppointmentResize = UsedAppointmentType.All;

        // Türkçe durum etiketleri (Labels)
        _storage.Appointments.Labels.Clear();
        AddLabel(ReservationStatus.Pending, "Onay Bekliyor", UiTheme.Amber);
        AddLabel(ReservationStatus.Confirmed, "Onaylandı", UiTheme.Primary);
        AddLabel(ReservationStatus.CheckedIn, "Giriş Yapıldı", UiTheme.Available);
        AddLabel(ReservationStatus.CheckedOut, "Çıkış Yapıldı", UiTheme.Maintenance);
        AddLabel(ReservationStatus.Cancelled, "İptal", UiTheme.Occupied);
        AddLabel(ReservationStatus.NoShow, "No-Show", UiTheme.Purple);

        _scheduler.EditAppointmentFormShowing += async (s, e) =>
        {
            e.Handled = true;
            if (e.Appointment.CustomFields["ResId"] is int resId && resId > 0)
            {
                var entity = await _services.Reservations.GetByIdAsync(resId);
                if (entity == null) return;
                using var frm = new ReservationEditForm(_services, entity);
                if (frm.ShowDialog(this) == DialogResult.OK) await LoadDataAsync();
            }
            else
            {
                int? roomId = e.Appointment.ResourceId is int rid ? rid : null;
                using var frm = new ReservationEditForm(_services, null, roomId, e.Appointment.Start.Date, e.Appointment.End.Date <= e.Appointment.Start.Date ? e.Appointment.Start.Date.AddDays(2) : e.Appointment.End.Date);
                if (frm.ShowDialog(this) == DialogResult.OK) await LoadDataAsync();
            }
        };

        _scheduler.AppointmentDrop += async (s, e) =>
        {
            if (_loading) return;
            if (e.EditedAppointment.CustomFields["ResId"] is not int resId || e.EditedAppointment.ResourceId is not int newRoomId) return;
            e.Allow = false;
            var res = await _services.Reservations.UpdateDatesFromSchedulerAsync(resId, newRoomId, e.EditedAppointment.Start, e.EditedAppointment.End);
            if (!res.Success) UiHelper.ShowWarning(res.Message);
            await LoadDataAsync();
        };

        _scheduler.AppointmentResized += async (s, e) =>
        {
            if (_loading) return;
            if (e.EditedAppointment.CustomFields["ResId"] is not int resId || e.EditedAppointment.ResourceId is not int roomId) return;
            e.Allow = false;
            var res = await _services.Reservations.UpdateDatesFromSchedulerAsync(resId, roomId, e.EditedAppointment.Start, e.EditedAppointment.End);
            if (!res.Success) UiHelper.ShowWarning(res.Message);
            await LoadDataAsync();
        };
    }

    private void AddLabel(ReservationStatus status, string displayName, Color color)
    {
        var lbl = _storage.Appointments.Labels.CreateNewLabel((int)status, displayName);
        lbl.SetColor(Color.FromArgb(225, color));
        _storage.Appointments.Labels.Add(lbl);
    }

    public async Task LoadDataAsync()
    {
        _loading = true;
        try
        {
            var rooms = await _services.Rooms.GetRoomsAsync();
            _reservations = await _services.Reservations.GetReservationsAsync();

            _scheduler.BeginUpdate();
            _storage.Appointments.Clear();
            _storage.Resources.Clear();

            foreach (var r in rooms.Where(x => x.IsActive))
            {
                var res = _storage.CreateResource(r.Id, $"Oda {r.RoomNumber} ({r.RoomTypeName})");
                res.CustomFields["Status"] = r.Status;
                _storage.Resources.Add(res);
            }

            foreach (var r in _reservations.Where(x => x.Status != ReservationStatus.Cancelled))
            {
                var apt = _storage.CreateAppointment(AppointmentType.Normal);
                apt.Start = r.CheckInDate.Date;
                apt.End = r.CheckOutDate.Date <= r.CheckInDate.Date ? r.CheckInDate.Date.AddDays(1) : r.CheckOutDate.Date;
                apt.AllDay = true;
                apt.ResourceId = r.RoomId;
                apt.Subject = $"{r.GuestName} ({r.ReservationCode})";
                apt.Description = r.DisplayDescription;
                apt.LabelKey = (int)r.Status;
                apt.CustomFields["ResId"] = r.Id;
                _storage.Appointments.Add(apt);
            }
            _scheduler.EndUpdate();

            _grdList.DataSource = _reservations;
            _vwList.PopulateColumns();
            foreach (var f in new[] { "Id", "GuestId", "RoomId", "Status", "StatusInt", "DisplaySubject", "DisplayDescription", "RoomPricePerNight", "BoardPricePerNight", "ActualCheckInDate", "ActualCheckOutDate" })
                if (_vwList.Columns[f] != null) _vwList.Columns[f].Visible = false;

            SetCol("ReservationCode", "Rez. Kodu", 125);
            SetCol("GuestName", "Misafir", 150);
            SetCol("GuestPhone", "Telefon", 115);
            SetCol("RoomNumber", "Oda", 60);
            SetCol("RoomTypeName", "Tip", 80);
            SetCol("CheckInDate", "Giriş", 90);
            SetCol("CheckOutDate", "Çıkış", 90);
            SetCol("Nights", "Gece", 55);
            SetCol("Adults", "Yet.", 45);
            SetCol("Children", "Çoc.", 45);
            SetCol("BoardTypeDisplay", "Pansiyon", 110);
            SetCol("TotalCharges", "Toplam", 105);
            SetCol("TotalPaid", "Ödenen", 105);
            SetCol("Balance", "Kalan", 105);
            SetCol("StatusDisplay", "Durum", 115);
            SetCol("Notes", "Notlar", 160);

            foreach (var f in new[] { "CheckInDate", "CheckOutDate" })
                if (_vwList.Columns[f] != null) UiHelper.SetDateFormat(_vwList.Columns[f]);
            foreach (var f in new[] { "TotalCharges", "TotalPaid", "Balance", "PrePayment", "TotalAmount" })
                if (_vwList.Columns[f] != null) UiHelper.SetCurrencyFormat(_vwList.Columns[f]);
        }
        finally
        {
            _loading = false;
        }
    }

    private ReservationListDto? GetSelectedDto()
    {
        if (_tabs.SelectedTabPageIndex == 0 && _scheduler.SelectedAppointments.Count > 0)
        {
            if (_scheduler.SelectedAppointments[0].CustomFields["ResId"] is int rid)
                return _reservations.FirstOrDefault(r => r.Id == rid);
        }
        return _vwList.GetFocusedRow() as ReservationListDto;
    }

    private async Task AddNewAsync()
    {
        using var frm = new ReservationEditForm(_services);
        if (frm.ShowDialog(this) == DialogResult.OK) await LoadDataAsync();
    }

    private async Task EditSelectedAsync()
    {
        var dto = GetSelectedDto();
        if (dto == null) { UiHelper.ShowWarning("Lütfen bir rezervasyon seçiniz."); return; }
        var entity = await _services.Reservations.GetByIdAsync(dto.Id);
        if (entity == null) return;
        using var frm = new ReservationEditForm(_services, entity);
        if (frm.ShowDialog(this) == DialogResult.OK) await LoadDataAsync();
    }

    private async Task QuickCheckInAsync()
    {
        var dto = GetSelectedDto();
        if (dto == null) { UiHelper.ShowWarning("Lütfen check-in yapılacak rezervasyonu seçiniz."); return; }
        if (!UiHelper.Confirm($"{dto.GuestName} (Oda {dto.RoomNumber}) için check-in işlemi yapılsın mı?")) return;
        var res = await _services.FrontDesk.CheckInAsync(dto.Id);
        if (!res.Success) UiHelper.ShowWarning(res.Message);
        else { UiHelper.ShowInfo(res.Message); await LoadDataAsync(); }
    }

    private async Task CancelSelectedAsync(bool isNoShow)
    {
        var dto = GetSelectedDto();
        if (dto == null) { UiHelper.ShowWarning("Lütfen bir rezervasyon seçiniz."); return; }
        var label = isNoShow ? "No-Show olarak işaretlemek" : "iptal etmek";
        if (!UiHelper.Confirm($"{dto.ReservationCode} ({dto.GuestName}) rezervasyonunu {label} istediğinize emin misiniz?")) return;
        var res = await _services.Reservations.CancelReservationAsync(dto.Id, isNoShow);
        if (!res.Success) UiHelper.ShowWarning(res.Message);
        else { UiHelper.ShowInfo(res.Message); await LoadDataAsync(); }
    }

    private async Task ShowAvailableRoomsDialogAsync()
    {
        if (_dtSearchOut.DateTime.Date <= _dtSearchIn.DateTime.Date)
        {
            UiHelper.ShowWarning("Çıkış tarihi, giriş tarihinden sonra olmalıdır.");
            return;
        }
        var avail = await _services.Rooms.GetAvailableRoomsAsync(_dtSearchIn.DateTime, _dtSearchOut.DateTime);
        var summary = avail.Count == 0
            ? "Seçilen tarihlerde müsait oda bulunamadı."
            : $"{_dtSearchIn.DateTime:dd.MM.yyyy} - {_dtSearchOut.DateTime:dd.MM.yyyy} tarihleri arasında {avail.Count} oda müsait:\n\n" +
              string.Join("\n", avail.Take(15).Select(r => $"• Oda {r.RoomNumber} ({r.RoomTypeName}) — {r.Capacity} Kişi — {r.NightlyPrice:N0} ₺/gece")) +
              (avail.Count > 15 ? $"\n... ve {avail.Count - 15} oda daha." : "");
        UiHelper.ShowInfo(summary, "Müsait Oda Sorgusu");
    }

    private void SetCol(string field, string caption, int width)
    {
        if (_vwList.Columns[field] == null) return;
        _vwList.Columns[field].Caption = caption;
        _vwList.Columns[field].Width = width;
    }
}
