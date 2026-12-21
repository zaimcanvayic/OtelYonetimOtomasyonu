using System.Drawing;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraReports.UI;
using DevExpress.XtraTab;
using OtelYonetim.Entities.DTOs;
using OtelYonetim.Entities.Enums;
using OtelYonetim.Services;
using OtelYonetim.UI.Forms;
using OtelYonetim.UI.Helpers;
using OtelYonetim.UI.Reports;

namespace OtelYonetim.UI.Controls;

public class FrontDeskControl : XtraUserControl
{
    private readonly AppServices _services;
    private readonly XtraTabControl _tabs = new() { Dock = DockStyle.Fill };
    private readonly GridControl _grdArrivals = new() { Dock = DockStyle.Fill };
    private readonly GridView _vwArrivals = new();
    private readonly GridControl _grdInHouse = new() { Dock = DockStyle.Fill };
    private readonly GridView _vwInHouse = new();
    private readonly GridControl _grdHistory = new() { Dock = DockStyle.Fill };
    private readonly GridView _vwHistory = new();

    public FrontDeskControl(AppServices services)
    {
        _services = services;
        Dock = DockStyle.Fill;

        var header = UiHelper.CreateModuleHeader(
            "Check-in / Check-out (Ön Büro)",
            "Tek tıkla check-in, erken giriş/geç çıkış, oda değiştirme ve otomatik hesap kesme",
            "frontdesk",
            UiTheme.Available,
            out var actions);

        var btnRefresh = UiHelper.CreateToolbarButton("Yenile", "refresh", UiTheme.Primary, 90);
        btnRefresh.Click += async (s, e) => await LoadDataAsync();
        var btnPrint = UiHelper.CreateToolbarButton("Fatura/Folyo", "print", UiTheme.Indigo, 115);
        btnPrint.Click += async (s, e) => await PrintInvoiceAsync();
        var btnAddCharge = UiHelper.CreateToolbarButton("Harcama Ekle", "add", UiTheme.Amber, 120);
        btnAddCharge.Click += async (s, e) => await AddChargeAsync();
        var btnSwap = UiHelper.CreateToolbarButton("Oda Değiştir", "swap", UiTheme.Teal, 115);
        btnSwap.Click += async (s, e) => await ChangeRoomAsync();
        var btnCheckOut = UiHelper.CreateToolbarButton("Check-out Yap", "logout", UiTheme.Occupied, 125);
        btnCheckOut.Click += async (s, e) => await CheckOutAsync();
        var btnCheckIn = UiHelper.CreateToolbarButton("Check-in Yap", "check", UiTheme.Available, 120);
        btnCheckIn.Click += async (s, e) => await CheckInAsync(early: false);
        var btnEarlyIn = UiHelper.CreateToolbarButton("Erken Giriş", "frontdesk", UiTheme.Primary, 110);
        btnEarlyIn.Click += async (s, e) => await CheckInAsync(early: true);

        actions.Controls.AddRange(new Control[] { btnRefresh, btnPrint, btnAddCharge, btnSwap, btnCheckOut, btnEarlyIn, btnCheckIn });

        var t1 = new XtraTabPage { Text = "Check-in Bekleyenler (Onaylı Rezervasyonlar)" };
        _grdArrivals.MainView = _vwArrivals;
        UiHelper.ConfigureStandardGrid(_grdArrivals, _vwArrivals, "CheckInBekleyenler");
        UiHelper.AttachStatusBadge(_vwArrivals, "StatusDisplay", UiHelper.GetStatusBadgeColors);
        t1.Controls.Add(_grdArrivals);

        var t2 = new XtraTabPage { Text = "Otelde Konaklayanlar (In-House / Check-out)" };
        _grdInHouse.MainView = _vwInHouse;
        UiHelper.ConfigureStandardGrid(_grdInHouse, _vwInHouse, "OteldeKonaklayanlar");
        UiHelper.AttachStatusBadge(_vwInHouse, "StatusDisplay", UiHelper.GetStatusBadgeColors);
        t2.Controls.Add(_grdInHouse);

        var t3 = new XtraTabPage { Text = "Tamamlanan Çıkışlar (Checked-out)" };
        _grdHistory.MainView = _vwHistory;
        UiHelper.ConfigureStandardGrid(_grdHistory, _vwHistory, "TamamlananCikislar");
        UiHelper.AttachStatusBadge(_vwHistory, "StatusDisplay", UiHelper.GetStatusBadgeColors);
        t3.Controls.Add(_grdHistory);

        _tabs.TabPages.AddRange(new[] { t1, t2, t3 });

        var body = new PanelControl
        {
            Dock = DockStyle.Fill,
            BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder,
            Padding = new Padding(12, 0, 12, 12)
        };
        body.Controls.Add(_tabs);

        Controls.Add(body);
        Controls.Add(header);

        Load += async (s, e) => await LoadDataAsync();
    }

    public async Task LoadDataAsync()
    {
        var all = await _services.Reservations.GetReservationsAsync();
        var arrivals = all.Where(r => r.Status is ReservationStatus.Confirmed or ReservationStatus.Pending).OrderBy(r => r.CheckInDate).ToList();
        var inHouse = all.Where(r => r.Status == ReservationStatus.CheckedIn).OrderBy(r => r.CheckOutDate).ToList();
        var checkedOut = all.Where(r => r.Status == ReservationStatus.CheckedOut).OrderByDescending(r => r.ActualCheckOutDate ?? r.CheckOutDate).ToList();

        BindGrid(_grdArrivals, _vwArrivals, arrivals);
        BindGrid(_grdInHouse, _vwInHouse, inHouse);
        BindGrid(_grdHistory, _vwHistory, checkedOut);

        _tabs.TabPages[0].Text = $"Check-in Bekleyenler ({arrivals.Count})";
        _tabs.TabPages[1].Text = $"Otelde Konaklayanlar ({inHouse.Count})";
        _tabs.TabPages[2].Text = $"Tamamlanan Çıkışlar ({checkedOut.Count})";
    }

    private static void BindGrid(GridControl grid, GridView vw, List<ReservationListDto> list)
    {
        grid.DataSource = list;
        vw.PopulateColumns();
        foreach (DevExpress.XtraGrid.Columns.GridColumn col in vw.Columns) col.Visible = false;

        Show(vw, "ReservationCode", "Rez. Kodu", 125, 0);
        Show(vw, "RoomNumber", "Oda", 65, 1);
        Show(vw, "RoomTypeName", "Tip", 85, 2);
        Show(vw, "GuestName", "Misafir", 160, 3);
        Show(vw, "GuestPhone", "Telefon", 120, 4);
        Show(vw, "CheckInDate", "Giriş", 90, 5);
        Show(vw, "CheckOutDate", "Çıkış", 90, 6);
        Show(vw, "Nights", "Gece", 55, 7);
        Show(vw, "BoardTypeDisplay", "Pansiyon", 110, 8);
        Show(vw, "TotalCharges", "Toplam Borç", 110, 9);
        Show(vw, "TotalPaid", "Ödenen", 105, 10);
        Show(vw, "Balance", "Kalan Bakiye", 110, 11);
        Show(vw, "StatusDisplay", "Durum", 110, 12);

        if (vw.Columns["CheckInDate"] != null) UiHelper.SetDateFormat(vw.Columns["CheckInDate"]);
        if (vw.Columns["CheckOutDate"] != null) UiHelper.SetDateFormat(vw.Columns["CheckOutDate"]);
        foreach (var f in new[] { "TotalCharges", "TotalPaid", "Balance" })
            if (vw.Columns[f] != null) UiHelper.SetCurrencyFormat(vw.Columns[f]);
    }

    private ReservationListDto? GetFocused() => _tabs.SelectedTabPageIndex switch
    {
        0 => _vwArrivals.GetFocusedRow() as ReservationListDto,
        1 => _vwInHouse.GetFocusedRow() as ReservationListDto,
        _ => _vwHistory.GetFocusedRow() as ReservationListDto
    };

    private async Task CheckInAsync(bool early)
    {
        var dto = _vwArrivals.GetFocusedRow() as ReservationListDto;
        if (dto == null) { _tabs.SelectedTabPageIndex = 0; UiHelper.ShowWarning("Check-in için 'Check-in Bekleyenler' sekmesinden bir rezervasyon seçiniz."); return; }
        var msg = early
            ? $"{dto.GuestName} (Oda {dto.RoomNumber}) için ERKEN GİRİŞ ücreti eklenerek check-in yapılsın mı?"
            : $"{dto.GuestName} (Oda {dto.RoomNumber}) için check-in işlemi yapılsın mı?";
        if (!UiHelper.Confirm(msg)) return;
        var res = await _services.FrontDesk.CheckInAsync(dto.Id, early);
        if (!res.Success) UiHelper.ShowWarning(res.Message);
        else { UiHelper.ShowInfo(res.Message); await LoadDataAsync(); }
    }

    private async Task ChangeRoomAsync()
    {
        var dto = GetFocused();
        if (dto == null) { UiHelper.ShowWarning("Lütfen bir kayıt seçiniz."); return; }
        using var frm = new RoomChangeForm(_services, dto);
        if (frm.ShowDialog(this) == DialogResult.OK) await LoadDataAsync();
    }

    private async Task AddChargeAsync()
    {
        var dto = _vwInHouse.GetFocusedRow() as ReservationListDto;
        if (dto == null) { _tabs.SelectedTabPageIndex = 1; UiHelper.ShowWarning("Harcama eklemek için 'Otelde Konaklayanlar' sekmesinden bir oda seçiniz."); return; }
        using var frm = new FolioItemAddForm(_services, dto.Id, $"Oda {dto.RoomNumber} - {dto.GuestName}");
        if (frm.ShowDialog(this) == DialogResult.OK) await LoadDataAsync();
    }

    private async Task CheckOutAsync()
    {
        var dto = _vwInHouse.GetFocusedRow() as ReservationListDto;
        if (dto == null) { _tabs.SelectedTabPageIndex = 1; UiHelper.ShowWarning("Check-out için 'Otelde Konaklayanlar' sekmesinden bir kayıt seçiniz."); return; }
        var summary = await _services.Folio.GetFolioSummaryAsync(dto.Id);
        if (summary == null) return;
        using var frm = new CheckOutForm(_services, summary);
        if (frm.ShowDialog(this) == DialogResult.OK)
        {
            await LoadDataAsync();
            if (UiHelper.Confirm("Check-out tamamlandı. Fatura önizlemesini açmak ister misiniz?"))
                await PrintInvoiceByIdAsync(dto.Id);
        }
    }

    private async Task PrintInvoiceAsync()
    {
        var dto = GetFocused();
        if (dto == null) { UiHelper.ShowWarning("Lütfen bir kayıt seçiniz."); return; }
        await PrintInvoiceByIdAsync(dto.Id);
    }

    private async Task PrintInvoiceByIdAsync(int reservationId)
    {
        var invDto = await _services.Payments.BuildInvoicePrintDtoAsync(reservationId);
        if (invDto == null) return;
        var report = ReportBuilder.BuildInvoiceReport(invDto);
        var printTool = new ReportPrintTool(report);
        printTool.ShowPreviewDialog();
    }

    private static void Show(GridView vw, string field, string caption, int width, int idx)
    {
        var c = vw.Columns[field];
        if (c == null) return;
        c.Visible = true;
        c.Caption = caption;
        c.Width = width;
        c.VisibleIndex = idx;
    }
}
