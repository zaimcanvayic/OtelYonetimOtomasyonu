using System.Drawing;
using DevExpress.Utils;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using OtelYonetim.Entities.DTOs;
using OtelYonetim.Services;
using OtelYonetim.Services.Helpers;
using OtelYonetim.UI.Helpers;

namespace OtelYonetim.UI.Controls;

public class DashboardControl : XtraUserControl
{
    private readonly AppServices _services;
    private readonly LabelControl _valOcc = new();
    private readonly LabelControl _valArr = new();
    private readonly LabelControl _valDep = new();
    private readonly LabelControl _valRooms = new();
    private readonly LabelControl _valRev = new();
    private readonly LabelControl _valBal = new();

    private readonly ChartControl _chartOcc = new();
    private readonly ChartControl _chartRev = new();
    private readonly ChartControl _chartType = new();
    private readonly GridControl _grdArr = new();
    private readonly GridView _vwArr = new();
    private readonly GridControl _grdDep = new();
    private readonly GridView _vwDep = new();

    public DashboardControl(AppServices services)
    {
        _services = services;
        Dock = DockStyle.Fill;
        BackColor = UiTheme.PageBg;

        var header = UiHelper.CreateModuleHeader(
            "Dashboard — Genel Bakış",
            $"Canlı otel durumu • {DateTime.Today:dd MMMM yyyy, dddd}",
            "dashboard",
            UiTheme.Primary,
            out var actions);
        var btnRefresh = UiHelper.CreateToolbarButton("Yenile", "refresh", UiTheme.Primary, 106);
        btnRefresh.Click += async (s, e) => await LoadDataAsync();
        actions.Controls.Add(btnRefresh);

        // Ana içerik paneli (#F8FAFC soğuk açık gri arka plan — beyaz kartlar net şekilde öne çıkar)
        var body = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.PageBg,
            Padding = new Padding(14, 0, 14, 14)
        };

        var tbl = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 6,
            RowCount = 3,
            BackColor = UiTheme.PageBg,
            Padding = new Padding(0),
            Margin = new Padding(0)
        };
        for (int c = 0; c < 6; c++)
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 6f));
        tbl.RowStyles.Add(new RowStyle(SizeType.Absolute, 118)); // KPI Kartları
        tbl.RowStyles.Add(new RowStyle(SizeType.Percent, 54f));  // Grafikler
        tbl.RowStyles.Add(new RowStyle(SizeType.Percent, 46f));  // Bugünkü giriş/çıkış & oda tipi dağılımı

        // 6 KPI Kartı (Temiz beyaz #FFFFFF, yuvarlatılmış, ince #E2E8F0 kenarlık, ferah ikon padding)
        tbl.Controls.Add(CreateKpiCard("DOLULUK ORANI", _valOcc, "Aktif konaklama oranı", UiTheme.Primary, "rooms"), 0, 0);
        tbl.Controls.Add(CreateKpiCard("BUGÜNKÜ GİRİŞ", _valArr, "Beklenen / yapılan", UiTheme.Emerald, "frontdesk"), 1, 0);
        tbl.Controls.Add(CreateKpiCard("BUGÜNKÜ ÇIKIŞ", _valDep, "Check-out listesi", UiTheme.Amber, "logout"), 2, 0);
        tbl.Controls.Add(CreateKpiCard("ODA DURUMU", _valRooms, "Boş / Dolu / Kirli", UiTheme.Teal, "housekeeping"), 3, 0);
        tbl.Controls.Add(CreateKpiCard("AYLIK TAHSİLAT", _valRev, "Bu ay toplam gelir", UiTheme.Indigo, "payments"), 4, 0);
        tbl.Controls.Add(CreateKpiCard("BEKLEYEN BAKİYE", _valBal, "Açık folyo alacakları", UiTheme.Rose, "folio"), 5, 0);

        // Grafikler (Satır 1)
        ConfigureCleanChart(_chartOcc);
        var cardOcc = WrapInCard("Son 14 Gün Doluluk Trendi (%)", _chartOcc);
        tbl.Controls.Add(cardOcc, 0, 1);
        tbl.SetColumnSpan(cardOcc, 3);

        ConfigureCleanChart(_chartRev);
        var cardRev = WrapInCard("Son 6 Ay Gelir Trendi (₺)", _chartRev);
        tbl.Controls.Add(cardRev, 3, 1);
        tbl.SetColumnSpan(cardRev, 3);

        // Alt Satır (Satır 2): Bugünkü Girişler, Bugünkü Çıkışlar, Oda Tipi Dağılımı
        ConfigureMiniGrid(_grdArr, _vwArr);
        var cardArr = WrapInCard("Bugünkü Girişler (Check-in)", _grdArr);
        tbl.Controls.Add(cardArr, 0, 2);
        tbl.SetColumnSpan(cardArr, 2);

        ConfigureMiniGrid(_grdDep, _vwDep);
        var cardDep = WrapInCard("Bugünkü Çıkışlar (Check-out)", _grdDep);
        tbl.Controls.Add(cardDep, 2, 2);
        tbl.SetColumnSpan(cardDep, 2);

        ConfigureCleanChart(_chartType);
        var cardType = WrapInCard("Oda Tipine Göre Dağılım", _chartType);
        tbl.Controls.Add(cardType, 4, 2);
        tbl.SetColumnSpan(cardType, 2);

        body.Controls.Add(tbl);
        Controls.Add(body);
        Controls.Add(header);

        Load += async (s, e) => await LoadDataAsync();
    }

    private static Control CreateKpiCard(string title, LabelControl valueLabel, string subtitle, Color accent, string icon)
    {
        var card = new SaaSCardPanel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(5, 2, 5, 8),
            Padding = new Padding(16, 14, 14, 12),
            CornerRadius = 12,
            CardBackColor = Color.White,
            BorderColor = UiTheme.CardBorder,
            TopAccentColor = accent
        };

        var iconBadge = new SaaSCardPanel
        {
            Size = new Size(34, 34),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(card.Width - 48, 16),
            CornerRadius = 9,
            CardBackColor = Color.FromArgb(24, accent),
            BorderColor = Color.FromArgb(45, accent),
            Padding = new Padding(7)
        };
        var pic = new PictureEdit
        {
            Dock = DockStyle.Fill,
            Properties = { ShowMenu = false, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder, SizeMode = DevExpress.XtraEditors.Controls.PictureSizeMode.Squeeze },
            BackColor = Color.Transparent
        };
        pic.SvgImage = SvgIconHelper.Get(icon, ColorTranslator.ToHtml(accent));
        iconBadge.Controls.Add(pic);

        var lblTitle = new LabelControl
        {
            Text = title,
            Location = new Point(16, 16),
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            Appearance = { Font = new Font("Segoe UI Semibold", 7.5f, FontStyle.Bold), ForeColor = UiTheme.TextSecondary }
        };

        valueLabel.Text = "—";
        valueLabel.Location = new Point(16, 39);
        valueLabel.AutoSizeMode = LabelAutoSizeMode.Horizontal;
        valueLabel.Appearance.Font = new Font("Segoe UI Semibold", 17f, FontStyle.Bold);
        valueLabel.Appearance.ForeColor = UiTheme.TextPrimary;

        var lblSub = new LabelControl
        {
            Text = subtitle,
            Location = new Point(16, 76),
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            Appearance = { Font = new Font("Segoe UI", 8f), ForeColor = UiTheme.TextSecondary }
        };

        card.Controls.AddRange(new Control[] { iconBadge, lblTitle, valueLabel, lblSub });
        card.Resize += (s, e) => iconBadge.Location = new Point(card.Width - 48, 16);
        return card;
    }

    private static Control WrapInCard(string title, Control inner)
    {
        var card = new SaaSCardPanel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(5),
            Padding = new Padding(16, 12, 16, 14),
            CornerRadius = 12,
            CardBackColor = Color.White,
            BorderColor = UiTheme.CardBorder
        };

        var lbl = new LabelControl
        {
            Text = title,
            Dock = DockStyle.Top,
            Height = 28,
            Appearance = { Font = new Font("Segoe UI Semibold", 10.25f, FontStyle.Bold), ForeColor = UiTheme.TextPrimary, TextOptions = { HotkeyPrefix = HKeyPrefix.Hide } },
            Padding = new Padding(2, 0, 0, 6)
        };

        inner.Dock = DockStyle.Fill;
        card.Controls.Add(inner);
        card.Controls.Add(lbl);
        return card;
    }

    private static void ConfigureCleanChart(ChartControl chart)
    {
        chart.BackColor = Color.White;
        chart.BorderOptions.Visibility = DefaultBoolean.False;
        chart.Padding.All = 0;
    }

    private static void ConfigureMiniGrid(GridControl grid, GridView view)
    {
        grid.MainView = view;
        grid.BackColor = Color.White;
        view.OptionsBehavior.Editable = false;
        view.OptionsView.ShowGroupPanel = false;
        view.OptionsView.ShowIndicator = false;
        view.OptionsView.ShowVerticalLines = DefaultBoolean.False;
        view.OptionsView.ShowHorizontalLines = DefaultBoolean.True;
        view.OptionsView.ColumnAutoWidth = true;
        view.OptionsView.EnableAppearanceEvenRow = true;
        view.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        view.RowHeight = 32;
        view.ColumnPanelRowHeight = 34;

        view.Appearance.HeaderPanel.BackColor = UiTheme.TableHeaderBg;
        view.Appearance.HeaderPanel.ForeColor = UiTheme.TextPrimary;
        view.Appearance.HeaderPanel.Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold);
        view.Appearance.HeaderPanel.Options.UseBackColor = true;
        view.Appearance.HeaderPanel.Options.UseForeColor = true;
        view.Appearance.HeaderPanel.Options.UseFont = true;

        view.Appearance.Row.BackColor = Color.White;
        view.Appearance.Row.ForeColor = UiTheme.TextPrimary;
        view.Appearance.Row.Font = new Font("Segoe UI", 9f);
        view.Appearance.Row.Options.UseBackColor = true;
        view.Appearance.Row.Options.UseForeColor = true;
        view.Appearance.Row.Options.UseFont = true;

        view.Appearance.EvenRow.BackColor = UiTheme.PageBg;
        view.Appearance.EvenRow.Options.UseBackColor = true;

        view.Appearance.HorzLine.BackColor = UiTheme.CardBorder;
        view.Appearance.HorzLine.Options.UseBackColor = true;

        UiHelper.AttachStatusBadge(view, "StatusDisplay", UiHelper.GetStatusBadgeColors);
    }

    public async Task LoadDataAsync()
    {
        try
        {
            var dto = await _services.Dashboard.GetSummaryAsync();

            _valOcc.Text = $"%{dto.OccupancyRate:N1}";
            _valArr.Text = dto.TodayCheckIns.ToString();
            _valDep.Text = dto.TodayCheckOuts.ToString();
            _valRooms.Text = $"{dto.AvailableRooms} / {dto.OccupiedRooms} / {dto.DirtyRooms}";
            _valRev.Text = $"{dto.MonthlyRevenue:N0} ₺";
            _valBal.Text = $"{dto.PendingBalance:N0} ₺";

            // 1. Doluluk Trend Grafiği (SplineArea)
            _chartOcc.Series.Clear();
            var sOcc = new Series("Doluluk (%)", ViewType.SplineArea)
            {
                DataSource = dto.OccupancyTrend,
                ArgumentDataMember = "Label"
            };
            sOcc.ValueDataMembers.AddRange("OccupancyRate");
            if (sOcc.View is SplineAreaSeriesView av)
            {
                av.Color = UiTheme.Primary;
                av.FillStyle.FillMode = FillMode.Solid;
                av.Transparency = 155;
                av.Border.Color = UiTheme.Primary;
                av.Border.Thickness = 2;
                av.MarkerVisibility = DefaultBoolean.True;
                if (av.MarkerOptions != null)
                {
                    av.MarkerOptions.Size = 7;
                    av.MarkerOptions.Kind = MarkerKind.Circle;
                }
            }
            _chartOcc.Series.Add(sOcc);
            _chartOcc.Legend.Visibility = DefaultBoolean.False;
            if (_chartOcc.Diagram is XYDiagram dOcc)
            {
                dOcc.DefaultPane.BackColor = Color.White;
                dOcc.DefaultPane.BorderVisible = false;
                dOcc.AxisY.WholeRange.SetMinMaxValues(0, 100);
                dOcc.AxisY.Label.TextPattern = "%{V:N0}";
                dOcc.AxisY.GridLines.Color = UiTheme.CardBorder;
                dOcc.AxisY.GridLines.Visible = true;
                dOcc.AxisX.GridLines.Visible = false;
                dOcc.AxisX.Label.Font = new Font("Segoe UI", 8.25f);
                dOcc.AxisY.Label.Font = new Font("Segoe UI", 8.25f);
            }
            _chartOcc.RefreshData();

            // 2. Aylık Gelir Grafiği (Bar)
            _chartRev.Series.Clear();
            var sRev = new Series("Tahsilat (₺)", ViewType.Bar)
            {
                DataSource = dto.RevenueTrend,
                ArgumentDataMember = "Label"
            };
            sRev.ValueDataMembers.AddRange("Amount");
            if (sRev.View is BarSeriesView bv)
            {
                bv.Color = UiTheme.Emerald;
                bv.Border.Visibility = DefaultBoolean.False;
                bv.FillStyle.FillMode = FillMode.Solid;
                bv.BarWidth = 0.55;
            }
            sRev.LabelsVisibility = DefaultBoolean.True;
            sRev.Label.TextPattern = "{V:#,##0} ₺";
            sRev.Label.Font = new Font("Segoe UI Semibold", 8f, FontStyle.Bold);
            _chartRev.Series.Add(sRev);
            _chartRev.Legend.Visibility = DefaultBoolean.False;
            if (_chartRev.Diagram is XYDiagram dRev)
            {
                dRev.DefaultPane.BackColor = Color.White;
                dRev.DefaultPane.BorderVisible = false;
                dRev.AxisY.Label.TextPattern = "{V:#,##0} ₺";
                dRev.AxisY.GridLines.Color = UiTheme.CardBorder;
                dRev.AxisY.GridLines.Visible = true;
                dRev.AxisX.GridLines.Visible = false;
                dRev.AxisX.Label.Font = new Font("Segoe UI", 8.25f);
                dRev.AxisY.Label.Font = new Font("Segoe UI", 8.25f);
            }
            _chartRev.RefreshData();

            // 3. Oda Tipi Dağılım Grafiği (Doughnut)
            _chartType.Series.Clear();
            var sPie = new Series("Oda Sayısı", ViewType.Doughnut)
            {
                DataSource = dto.RoomTypeBreakdown,
                ArgumentDataMember = "RoomTypeName"
            };
            sPie.ValueDataMembers.AddRange("TotalRooms");
            sPie.LabelsVisibility = DefaultBoolean.True;
            sPie.Label.TextPattern = "{A}: {V}";
            sPie.Label.Font = new Font("Segoe UI Semibold", 8.25f, FontStyle.Bold);
            if (sPie.Label is PieSeriesLabel pl)
            {
                pl.Position = PieSeriesLabelPosition.TwoColumns;
            }
            if (sPie.View is DoughnutSeriesView dv)
            {
                dv.HoleRadiusPercent = 56;
                dv.Border.Color = Color.White;
                dv.Border.Thickness = 2;
            }
            _chartType.PaletteName = "Office 2013";
            _chartType.Series.Add(sPie);
            _chartType.Legend.Visibility = DefaultBoolean.True;
            _chartType.Legend.AlignmentHorizontal = LegendAlignmentHorizontal.Center;
            _chartType.Legend.AlignmentVertical = LegendAlignmentVertical.BottomOutside;
            _chartType.Legend.Direction = LegendDirection.LeftToRight;
            _chartType.Legend.Border.Visibility = DefaultBoolean.False;
            _chartType.Legend.Font = new Font("Segoe UI", 8.5f);
            _chartType.RefreshData();

            // 4. Bugünkü giriş/çıkış tabloları
            BindMini(_grdArr, _vwArr, dto.TodayArrivals);
            BindMini(_grdDep, _vwDep, dto.TodayDepartures);
        }
        catch (Exception ex)
        {
            FileLogger.Error("Dashboard yükleme hatası", ex);
            UiHelper.ShowError($"Dashboard verileri yüklenirken hata oluştu:\n{ex.Message}");
        }
    }

    private static void BindMini(GridControl grid, GridView view, List<ReservationListDto> list)
    {
        grid.DataSource = list;
        view.PopulateColumns();
        foreach (DevExpress.XtraGrid.Columns.GridColumn col in view.Columns)
            col.Visible = false;

        ShowCol(view, "RoomNumber", "Oda", 55, 0);
        ShowCol(view, "GuestName", "Misafir", 145, 1);
        ShowCol(view, "StatusDisplay", "Durum", 112, 2);
        ShowCol(view, "Balance", "Kalan", 95, 3, "#,##0 '₺'", bold: true);
    }

    private static void ShowCol(GridView view, string field, string caption, int width, int index, string? fmt = null, bool bold = false)
    {
        var c = view.Columns[field];
        if (c == null) return;
        c.Visible = true;
        c.Caption = caption;
        c.Width = width;
        c.VisibleIndex = index;
        if (fmt != null)
        {
            c.DisplayFormat.FormatType = FormatType.Numeric;
            c.DisplayFormat.FormatString = fmt;
        }
        if (bold)
        {
            c.AppearanceCell.Font = new Font("Segoe UI Semibold", 9f, FontStyle.Bold);
            c.AppearanceCell.Options.UseFont = true;
        }
    }
}
