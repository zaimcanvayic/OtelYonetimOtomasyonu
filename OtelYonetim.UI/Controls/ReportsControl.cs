using System.Drawing;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraPivotGrid;
using DevExpress.XtraPrinting;
using DevExpress.XtraReports.UI;
using DevExpress.XtraTab;
using OtelYonetim.Entities.DTOs;
using OtelYonetim.Services;
using OtelYonetim.UI.Helpers;
using OtelYonetim.UI.Reports;

namespace OtelYonetim.UI.Controls;

public class ReportsControl : XtraUserControl
{
    private readonly AppServices _services;
    private readonly XtraTabControl _tabs = new() { Dock = DockStyle.Fill };
    private readonly DateEdit _dtFrom = new();
    private readonly DateEdit _dtTo = new();
    private readonly PivotGridControl _pivotRev = new() { Dock = DockStyle.Fill };
    private readonly GridControl _grdOcc = new() { Dock = DockStyle.Fill };
    private readonly GridView _vwOcc = new();
    private readonly GridControl _grdGuests = new() { Dock = DockStyle.Fill };
    private readonly GridView _vwGuests = new();
    private List<OccupancyReportItem> _occData = new();
    private List<RevenueReportItem> _revData = new();
    private List<GuestReportItem> _guestData = new();

    public ReportsControl(AppServices services)
    {
        _services = services;
        Dock = DockStyle.Fill;

        var header = UiHelper.CreateModuleHeader(
            "Raporlar ve Analizler",
            "Günlük/aylık doluluk, gelir analizi (PivotGrid), müşteri raporu — Excel/PDF dışa aktarma",
            "reports",
            UiTheme.Purple,
            out var actions);

        var btnExcel = UiHelper.CreateToolbarButton("Excel Aktar", "excel", UiTheme.Available, 110);
        btnExcel.Click += (s, e) => ExportExcel();
        var btnPrint = UiHelper.CreateToolbarButton("Rapor Yazdır / PDF", "pdf", UiTheme.Occupied, 145);
        btnPrint.Click += (s, e) => PrintCurrentReport();
        var btnRun = UiHelper.CreateToolbarButton("Raporu Getir", "refresh", UiTheme.Primary, 115);
        btnRun.Click += async (s, e) => await LoadDataAsync();

        actions.Controls.AddRange(new Control[] { btnExcel, btnPrint, btnRun });

        var filterBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 40,
            Padding = new Padding(14, 6, 14, 4),
            FlowDirection = FlowDirection.LeftToRight
        };
        _dtFrom.DateTime = DateTime.Today.AddDays(-30);
        _dtFrom.Width = 115;
        _dtFrom.Properties.DisplayFormat.FormatString = "dd.MM.yyyy";
        _dtTo.DateTime = DateTime.Today;
        _dtTo.Width = 115;
        _dtTo.Properties.DisplayFormat.FormatString = "dd.MM.yyyy";
        filterBar.Controls.Add(new LabelControl { Text = "Başlangıç:", Margin = new Padding(0, 5, 4, 0) });
        filterBar.Controls.Add(_dtFrom);
        filterBar.Controls.Add(new LabelControl { Text = "  Bitiş:", Margin = new Padding(8, 5, 4, 0) });
        filterBar.Controls.Add(_dtTo);

        // Tab 1: Gelir Pivot Analizi
        var tRev = new XtraTabPage { Text = "Gelir Raporu (PivotGrid Analizi)" };
        tRev.Controls.Add(_pivotRev);

        // Tab 2: Doluluk Raporu
        var tOcc = new XtraTabPage { Text = "Günlük / Aylık Doluluk Raporu" };
        _grdOcc.MainView = _vwOcc;
        UiHelper.ConfigureStandardGrid(_grdOcc, _vwOcc, "DolulukRaporu");
        tOcc.Controls.Add(_grdOcc);

        // Tab 3: Müşteri Raporu
        var tGuest = new XtraTabPage { Text = "Müşteri Analiz Raporu" };
        _grdGuests.MainView = _vwGuests;
        UiHelper.ConfigureStandardGrid(_grdGuests, _vwGuests, "MusteriRaporu");
        tGuest.Controls.Add(_grdGuests);

        _tabs.TabPages.AddRange(new[] { tRev, tOcc, tGuest });

        var body = new PanelControl { Dock = DockStyle.Fill, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder, Padding = new Padding(12, 0, 12, 12) };
        body.Controls.Add(_tabs);
        body.Controls.Add(filterBar);

        Controls.Add(body);
        Controls.Add(header);

        Load += async (s, e) => await LoadDataAsync();
    }

    public async Task LoadDataAsync()
    {
        var from = _dtFrom.DateTime.Date;
        var to = _dtTo.DateTime.Date;
        if (to < from) { UiHelper.ShowWarning("Bitiş tarihi başlangıç tarihinden önce olamaz."); return; }

        _revData = await _services.Reports.GetRevenueReportAsync(from, to);
        _occData = await _services.Reports.GetOccupancyReportAsync(from, to);
        _guestData = await _services.Reports.GetGuestReportAsync();

        // PivotGrid Gelir Analizi
        _pivotRev.DataSource = _revData;
        _pivotRev.Fields.Clear();
        _pivotRev.Fields.Add(new PivotGridField("MonthLabel", PivotArea.RowArea) { Caption = "Ay" });
        _pivotRev.Fields.Add(new PivotGridField("RoomTypeName", PivotArea.RowArea) { Caption = "Oda Tipi" });
        _pivotRev.Fields.Add(new PivotGridField("Category", PivotArea.ColumnArea) { Caption = "Gelir Kategorisi" });
        _pivotRev.Fields.Add(new PivotGridField("SubTotal", PivotArea.DataArea) { Caption = "KDV Hariç", CellFormat = { FormatType = DevExpress.Utils.FormatType.Numeric, FormatString = "#,##0.00 ₺" } });
        _pivotRev.Fields.Add(new PivotGridField("VatAmount", PivotArea.DataArea) { Caption = "KDV", CellFormat = { FormatType = DevExpress.Utils.FormatType.Numeric, FormatString = "#,##0.00 ₺" } });
        _pivotRev.Fields.Add(new PivotGridField("TotalAmount", PivotArea.DataArea) { Caption = "Toplam (₺)", CellFormat = { FormatType = DevExpress.Utils.FormatType.Numeric, FormatString = "#,##0.00 ₺" } });
        _pivotRev.OptionsView.ShowColumnGrandTotals = true;
        _pivotRev.OptionsView.ShowRowGrandTotals = true;

        // Doluluk Grid
        _grdOcc.DataSource = _occData;
        _vwOcc.PopulateColumns();
        if (_vwOcc.Columns["Date"] != null) { _vwOcc.Columns["Date"].Caption = "Tarih"; UiHelper.SetDateFormat(_vwOcc.Columns["Date"]); }
        if (_vwOcc.Columns["MonthLabel"] != null) _vwOcc.Columns["MonthLabel"].Caption = "Ay";
        if (_vwOcc.Columns["TotalRooms"] != null) _vwOcc.Columns["TotalRooms"].Caption = "Toplam Oda";
        if (_vwOcc.Columns["OccupiedRooms"] != null) _vwOcc.Columns["OccupiedRooms"].Caption = "Dolu";
        if (_vwOcc.Columns["AvailableRooms"] != null) _vwOcc.Columns["AvailableRooms"].Caption = "Boş";
        if (_vwOcc.Columns["OccupancyRate"] != null) { _vwOcc.Columns["OccupancyRate"].Caption = "Doluluk (%)"; _vwOcc.Columns["OccupancyRate"].DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric; _vwOcc.Columns["OccupancyRate"].DisplayFormat.FormatString = "'%'0.0"; }
        if (_vwOcc.Columns["EstimatedRevenue"] != null) { _vwOcc.Columns["EstimatedRevenue"].Caption = "Günlük Tahmini Gelir"; UiHelper.SetCurrencyFormat(_vwOcc.Columns["EstimatedRevenue"]); }

        // Müşteri Grid
        _grdGuests.DataSource = _guestData;
        _vwGuests.PopulateColumns();
        if (_vwGuests.Columns["FullName"] != null) _vwGuests.Columns["FullName"].Caption = "Ad Soyad";
        if (_vwGuests.Columns["IdentityNumber"] != null) _vwGuests.Columns["IdentityNumber"].Caption = "TC / Pasaport";
        if (_vwGuests.Columns["Phone"] != null) _vwGuests.Columns["Phone"].Caption = "Telefon";
        if (_vwGuests.Columns["City"] != null) _vwGuests.Columns["City"].Caption = "Şehir";
        if (_vwGuests.Columns["Nationality"] != null) _vwGuests.Columns["Nationality"].Caption = "Uyruk";
        if (_vwGuests.Columns["IsVip"] != null) _vwGuests.Columns["IsVip"].Caption = "VIP";
        if (_vwGuests.Columns["StayCount"] != null) _vwGuests.Columns["StayCount"].Caption = "Konaklama Sayısı";
        if (_vwGuests.Columns["TotalNights"] != null) _vwGuests.Columns["TotalNights"].Caption = "Toplam Gece";
        if (_vwGuests.Columns["TotalSpent"] != null) { _vwGuests.Columns["TotalSpent"].Caption = "Toplam Harcama"; UiHelper.SetCurrencyFormat(_vwGuests.Columns["TotalSpent"]); }
        if (_vwGuests.Columns["PreferredRoomType"] != null) _vwGuests.Columns["PreferredRoomType"].Caption = "Tercih Edilen Tip";
        if (_vwGuests.Columns["LastCheckIn"] != null) { _vwGuests.Columns["LastCheckIn"].Caption = "Son Geliş"; UiHelper.SetDateFormat(_vwGuests.Columns["LastCheckIn"]); }
    }

    private void ExportExcel()
    {
        if (_tabs.SelectedTabPageIndex == 0)
        {
            using var sfd = new SaveFileDialog { Filter = "Excel (*.xlsx)|*.xlsx", FileName = $"GelirPivot_{DateTime.Now:yyyyMMdd}.xlsx" };
            if (sfd.ShowDialog() == DialogResult.OK)
            {
                _pivotRev.ExportToXlsx(sfd.FileName);
                UiHelper.ShowInfo($"Pivot rapor dışa aktarıldı:\n{sfd.FileName}");
            }
        }
        else if (_tabs.SelectedTabPageIndex == 1)
            UiHelper.ExportGridToExcel(_grdOcc, "DolulukRaporu");
        else
            UiHelper.ExportGridToExcel(_grdGuests, "MusteriRaporu");
    }

    private void PrintCurrentReport()
    {
        var subtitle = $"Tarih Aralığı: {_dtFrom.DateTime:dd.MM.yyyy} - {_dtTo.DateTime:dd.MM.yyyy}";
        XtraReport report;
        if (_tabs.SelectedTabPageIndex == 0)
        {
            report = ReportBuilder.BuildSimpleTableReport("GELİR ANALİZ RAPORU", subtitle, _revData, new[]
            {
                ("Tarih", "Date", 85f, TextAlignment.MiddleLeft, "{0:dd.MM.yyyy}"),
                ("Kategori", "Category", 120f, TextAlignment.MiddleLeft, null),
                ("Oda Tipi", "RoomTypeName", 100f, TextAlignment.MiddleLeft, null),
                ("Ödeme", "PaymentMethod", 100f, TextAlignment.MiddleLeft, null),
                ("KDV Hariç", "SubTotal", 110f, TextAlignment.MiddleRight, "{0:N2} ₺"),
                ("KDV", "VatAmount", 90f, TextAlignment.MiddleRight, "{0:N2} ₺"),
                ("Toplam", "TotalAmount", 120f, TextAlignment.MiddleRight, "{0:N2} ₺")
            });
        }
        else if (_tabs.SelectedTabPageIndex == 1)
        {
            report = ReportBuilder.BuildSimpleTableReport("DOLULUK RAPORU", subtitle, _occData, new[]
            {
                ("Tarih", "Date", 100f, TextAlignment.MiddleLeft, "{0:dd.MM.yyyy}"),
                ("Toplam Oda", "TotalRooms", 95f, TextAlignment.MiddleCenter, null),
                ("Dolu", "OccupiedRooms", 80f, TextAlignment.MiddleCenter, null),
                ("Boş", "AvailableRooms", 80f, TextAlignment.MiddleCenter, null),
                ("Doluluk %", "OccupancyRate", 95f, TextAlignment.MiddleRight, "%{0:N1}"),
                ("Tahmini Gelir", "EstimatedRevenue", 150f, TextAlignment.MiddleRight, "{0:N2} ₺")
            });
        }
        else
        {
            report = ReportBuilder.BuildSimpleTableReport("MÜŞTERİ ANALİZ RAPORU", $"Rapor Tarihi: {DateTime.Today:dd.MM.yyyy}", _guestData, new[]
            {
                ("Ad Soyad", "FullName", 160f, TextAlignment.MiddleLeft, null),
                ("TC/Pasaport", "IdentityNumber", 110f, TextAlignment.MiddleLeft, null),
                ("Şehir", "City", 90f, TextAlignment.MiddleLeft, null),
                ("Konaklama", "StayCount", 75f, TextAlignment.MiddleCenter, null),
                ("Gece", "TotalNights", 65f, TextAlignment.MiddleCenter, null),
                ("Toplam Harcama", "TotalSpent", 125f, TextAlignment.MiddleRight, "{0:N2} ₺"),
                ("Tercih", "PreferredRoomType", 90f, TextAlignment.MiddleLeft, null)
            });
        }
        new ReportPrintTool(report).ShowPreviewDialog();
    }
}
