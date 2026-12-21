using System.Drawing;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraReports.UI;
using DevExpress.XtraTab;
using OtelYonetim.Entities.DTOs;
using OtelYonetim.Entities.Enums;
using OtelYonetim.Entities.Models;
using OtelYonetim.Services;
using OtelYonetim.UI.Forms;
using OtelYonetim.UI.Helpers;
using OtelYonetim.UI.Reports;

namespace OtelYonetim.UI.Controls;

public class FolioControl : XtraUserControl
{
    private readonly AppServices _services;
    private readonly XtraTabControl _tabs = new() { Dock = DockStyle.Fill };
    private readonly LookUpEdit _cmbRes = new();
    private readonly LabelControl _lblSub = new();
    private readonly LabelControl _lblVat = new();
    private readonly LabelControl _lblTotal = new();
    private readonly LabelControl _lblPaid = new();
    private readonly LabelControl _lblBal = new();
    private readonly GridControl _grdItems = new() { Dock = DockStyle.Fill };
    private readonly GridView _vwItems = new();
    private readonly GridControl _grdServices = new() { Dock = DockStyle.Fill };
    private readonly GridView _vwServices = new();
    private FolioSummaryDto? _currentSummary;

    public FolioControl(AppServices services)
    {
        _services = services;
        Dock = DockStyle.Fill;

        var header = UiHelper.CreateModuleHeader(
            "Folio ve Ekstra Hizmetler",
            "Oda harcamaları (minibar, restoran, spa, çamaşır) ve ekstra hizmet tanımları",
            "folio",
            UiTheme.Amber,
            out var actions);

        var btnRefresh = UiHelper.CreateToolbarButton("Yenile", "refresh", UiTheme.Primary, 90);
        btnRefresh.Click += async (s, e) => await LoadDataAsync();
        var btnPrint = UiHelper.CreateToolbarButton("Folyo/PDF", "pdf", UiTheme.Occupied, 105);
        btnPrint.Click += async (s, e) => await PrintFolioAsync();
        var btnPay = UiHelper.CreateToolbarButton("Ödeme Al", "payments", UiTheme.Available, 100);
        btnPay.Click += async (s, e) => await AddPaymentAsync();
        var btnDel = UiHelper.CreateToolbarButton("Sil", "delete", UiTheme.Occupied, 80);
        btnDel.Click += async (s, e) => await DeleteSelectedAsync();
        var btnAdd = UiHelper.CreateToolbarButton("Yeni Ekle", "add", UiTheme.Available, 105);
        btnAdd.Click += async (s, e) => await AddNewAsync();

        actions.Controls.AddRange(new Control[] { btnRefresh, btnPrint, btnPay, btnDel, btnAdd });

        // Tab 1: Oda Folyo Hareketleri
        var tabFolio = new XtraTabPage { Text = "Oda / Rezervasyon Folyosu" };
        var topStrip = new PanelControl { Dock = DockStyle.Top, Height = 104, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder, Padding = new Padding(8) };

        var pickRow = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 36, FlowDirection = FlowDirection.LeftToRight };
        pickRow.Controls.Add(new LabelControl { Text = "Rezervasyon / Oda Seçiniz:", Margin = new Padding(0, 6, 8, 0), Appearance = { Font = UiTheme.SubHeadingFont(9.25f) } });
        _cmbRes.Width = 380;
        _cmbRes.EditValueChanged += async (s, e) => await LoadSelectedFolioAsync();
        pickRow.Controls.Add(_cmbRes);

        var summaryTbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 5, RowCount = 1, Padding = new Padding(0, 4, 0, 0) };
        for (int i = 0; i < 5; i++) summaryTbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20f));
        summaryTbl.Controls.Add(MiniMetric("KDV Hariç", _lblSub, UiTheme.Maintenance), 0, 0);
        summaryTbl.Controls.Add(MiniMetric("Toplam KDV", _lblVat, UiTheme.Amber), 1, 0);
        summaryTbl.Controls.Add(MiniMetric("Genel Toplam", _lblTotal, UiTheme.Primary), 2, 0);
        summaryTbl.Controls.Add(MiniMetric("Ödenen", _lblPaid, UiTheme.Available), 3, 0);
        summaryTbl.Controls.Add(MiniMetric("Kalan Bakiye", _lblBal, UiTheme.Occupied), 4, 0);

        topStrip.Controls.Add(summaryTbl);
        topStrip.Controls.Add(pickRow);

        _grdItems.MainView = _vwItems;
        UiHelper.ConfigureStandardGrid(_grdItems, _vwItems, "FolyoHareketleri");
        tabFolio.Controls.Add(_grdItems);
        tabFolio.Controls.Add(topStrip);

        // Tab 2: Ekstra Hizmet Tanımları
        var tabSvc = new XtraTabPage { Text = "Ekstra Hizmet Tanımları" };
        _grdServices.MainView = _vwServices;
        UiHelper.ConfigureStandardGrid(_grdServices, _vwServices, "HizmetTanimlari");
        _vwServices.DoubleClick += async (s, e) => await EditServiceAsync();
        tabSvc.Controls.Add(_grdServices);

        _tabs.TabPages.Add(tabFolio);
        _tabs.TabPages.Add(tabSvc);

        var body = new PanelControl { Dock = DockStyle.Fill, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder, Padding = new Padding(12, 0, 12, 12) };
        body.Controls.Add(_tabs);

        Controls.Add(body);
        Controls.Add(header);

        Load += async (s, e) => await LoadDataAsync();
    }

    private static Control MiniMetric(string title, LabelControl val, Color color)
    {
        var p = new PanelControl { Dock = DockStyle.Fill, Margin = new Padding(3), Padding = new Padding(10, 4, 10, 4), BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple };
        var l = new LabelControl { Text = title, Dock = DockStyle.Top, Height = 16, Appearance = { Font = new Font("Segoe UI", 8f), ForeColor = Color.Gray } };
        val.Text = "0,00 ₺";
        val.Dock = DockStyle.Fill;
        val.Appearance.Font = new Font("Segoe UI Semibold", 12.5f, FontStyle.Bold);
        val.Appearance.ForeColor = color;
        p.Controls.Add(val);
        p.Controls.Add(l);
        return p;
    }

    public async Task LoadDataAsync()
    {
        var resList = await _services.Reservations.GetReservationsAsync();
        resList = resList.Where(r => r.Status != ReservationStatus.Cancelled).ToList();
        var prevId = _cmbRes.EditValue as int?;

        _cmbRes.Properties.DataSource = resList;
        _cmbRes.Properties.DisplayMember = "DisplaySubject";
        _cmbRes.Properties.ValueMember = "Id";
        _cmbRes.Properties.Columns.Clear();
        _cmbRes.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo("RoomNumber", "Oda"));
        _cmbRes.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo("ReservationCode", "Kod"));
        _cmbRes.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo("GuestName", "Misafir"));
        _cmbRes.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo("StatusDisplay", "Durum"));

        if (prevId.HasValue && resList.Any(x => x.Id == prevId.Value))
            _cmbRes.EditValue = prevId.Value;
        else
            _cmbRes.EditValue = resList.FirstOrDefault(x => x.Status == ReservationStatus.CheckedIn)?.Id ?? resList.FirstOrDefault()?.Id;

        await LoadSelectedFolioAsync();

        var services = await _services.Folio.GetServiceDefinitionsAsync();
        _grdServices.DataSource = services;
        _vwServices.PopulateColumns();
        foreach (var f in new[] { "Id", "FolioItems", "Category" })
            if (_vwServices.Columns[f] != null) _vwServices.Columns[f].Visible = false;
        SetCol(_vwServices, "Name", "Hizmet Adı", 200);
        SetCol(_vwServices, "UnitPrice", "Birim Fiyat", 110);
        SetCol(_vwServices, "VatRate", "KDV %", 70);
        SetCol(_vwServices, "Unit", "Birim", 80);
        SetCol(_vwServices, "IsActive", "Aktif", 60);
        SetCol(_vwServices, "Description", "Açıklama", 240);
        if (_vwServices.Columns["UnitPrice"] != null) UiHelper.SetCurrencyFormat(_vwServices.Columns["UnitPrice"]);
    }

    private async Task LoadSelectedFolioAsync()
    {
        if (_cmbRes.EditValue is not int rid)
        {
            _currentSummary = null;
            _grdItems.DataSource = null;
            return;
        }
        _currentSummary = await _services.Folio.GetFolioSummaryAsync(rid);
        if (_currentSummary == null) return;

        _lblSub.Text = $"{_currentSummary.SubTotal:N2} ₺";
        _lblVat.Text = $"{_currentSummary.VatAmount:N2} ₺";
        _lblTotal.Text = $"{_currentSummary.GrandTotal:N2} ₺";
        _lblPaid.Text = $"{_currentSummary.TotalPaid:N2} ₺";
        _lblBal.Text = $"{_currentSummary.Balance:N2} ₺";
        _lblBal.Appearance.ForeColor = _currentSummary.Balance > 0 ? UiTheme.Occupied : UiTheme.Available;

        _grdItems.DataSource = _currentSummary.Items;
        _vwItems.PopulateColumns();
        foreach (var f in new[] { "Id", "ReservationId", "ItemType" })
            if (_vwItems.Columns[f] != null) _vwItems.Columns[f].Visible = false;
        SetCol(_vwItems, "TransactionDate", "Tarih", 115);
        SetCol(_vwItems, "CategoryName", "Kategori", 110);
        SetCol(_vwItems, "ItemTypeDisplay", "Tür", 105);
        SetCol(_vwItems, "Description", "Açıklama", 240);
        SetCol(_vwItems, "Quantity", "Miktar", 70);
        SetCol(_vwItems, "UnitPrice", "Birim Fiyat", 105);
        SetCol(_vwItems, "VatRate", "KDV %", 65);
        SetCol(_vwItems, "SubTotal", "Ara Toplam", 105);
        SetCol(_vwItems, "VatAmount", "KDV", 90);
        SetCol(_vwItems, "TotalAmount", "Toplam", 110);
        SetCol(_vwItems, "AddedByName", "Ekleyen", 120);

        if (_vwItems.Columns["TransactionDate"] != null) UiHelper.SetDateFormat(_vwItems.Columns["TransactionDate"], true);
        foreach (var f in new[] { "UnitPrice", "SubTotal", "VatAmount", "TotalAmount" })
            if (_vwItems.Columns[f] != null) UiHelper.SetCurrencyFormat(_vwItems.Columns[f]);
    }

    private async Task AddNewAsync()
    {
        if (_tabs.SelectedTabPageIndex == 1)
        {
            using var frm = new ServiceDefinitionEditForm(_services);
            if (frm.ShowDialog(this) == DialogResult.OK) await LoadDataAsync();
        }
        else
        {
            if (_currentSummary == null) { UiHelper.ShowWarning("Lütfen bir rezervasyon seçiniz."); return; }
            using var frm = new FolioItemAddForm(_services, _currentSummary.ReservationId, $"Oda {_currentSummary.RoomNumber} - {_currentSummary.GuestName}");
            if (frm.ShowDialog(this) == DialogResult.OK) await LoadSelectedFolioAsync();
        }
    }

    private async Task EditServiceAsync()
    {
        if (_vwServices.GetFocusedRow() is not ServiceDefinition svc) return;
        using var frm = new ServiceDefinitionEditForm(_services, svc);
        if (frm.ShowDialog(this) == DialogResult.OK) await LoadDataAsync();
    }

    private async Task DeleteSelectedAsync()
    {
        if (_tabs.SelectedTabPageIndex == 1)
        {
            if (_vwServices.GetFocusedRow() is not ServiceDefinition svc) return;
            if (!UiHelper.Confirm($"'{svc.Name}' hizmetini silmek istediğinize emin misiniz?")) return;
            var res = await _services.Folio.DeleteServiceDefinitionAsync(svc.Id);
            if (!res.Success) UiHelper.ShowWarning(res.Message); else await LoadDataAsync();
        }
        else
        {
            if (_vwItems.GetFocusedRow() is not FolioItemDto item) return;
            if (!UiHelper.Confirm($"'{item.Description}' ({item.TotalAmount:N2} ₺) kalemini silmek istediğinize emin misiniz?")) return;
            var res = await _services.Folio.DeleteFolioItemAsync(item.Id);
            if (!res.Success) UiHelper.ShowWarning(res.Message); else await LoadSelectedFolioAsync();
        }
    }

    private async Task AddPaymentAsync()
    {
        if (_currentSummary == null) { UiHelper.ShowWarning("Lütfen bir rezervasyon seçiniz."); return; }
        using var frm = new PaymentAddForm(_services, _currentSummary.ReservationId, Math.Max(0, _currentSummary.Balance));
        if (frm.ShowDialog(this) == DialogResult.OK) await LoadSelectedFolioAsync();
    }

    private async Task PrintFolioAsync()
    {
        if (_currentSummary == null) return;
        var invDto = await _services.Payments.BuildInvoicePrintDtoAsync(_currentSummary.ReservationId);
        if (invDto == null) return;
        var report = ReportBuilder.BuildInvoiceReport(invDto);
        new ReportPrintTool(report).ShowPreviewDialog();
    }

    private static void SetCol(GridView vw, string field, string caption, int width)
    {
        if (vw.Columns[field] == null) return;
        vw.Columns[field].Caption = caption;
        vw.Columns[field].Width = width;
    }
}
