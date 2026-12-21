using System.Drawing;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraReports.UI;
using DevExpress.XtraTab;
using OtelYonetim.Entities.DTOs;
using OtelYonetim.Entities.Models;
using OtelYonetim.Services;
using OtelYonetim.UI.Forms;
using OtelYonetim.UI.Helpers;
using OtelYonetim.UI.Reports;

namespace OtelYonetim.UI.Controls;

public class PaymentsControl : XtraUserControl
{
    private readonly AppServices _services;
    private readonly XtraTabControl _tabs = new() { Dock = DockStyle.Fill };
    private readonly GridControl _grdPayments = new() { Dock = DockStyle.Fill };
    private readonly GridView _vwPayments = new();
    private readonly GridControl _grdInvoices = new() { Dock = DockStyle.Fill };
    private readonly GridView _vwInvoices = new();
    private readonly LabelControl _lblTotal = new();

    public PaymentsControl(AppServices services)
    {
        _services = services;
        Dock = DockStyle.Fill;

        var header = UiHelper.CreateModuleHeader(
            "Ödeme ve Fatura Yönetimi",
            "Nakit, kart, havale tahsilatları, kısmi ödeme ve XtraReport yazdırılabilir/PDF fatura",
            "payments",
            UiTheme.Available,
            out var actions);

        var btnRefresh = UiHelper.CreateToolbarButton("Yenile", "refresh", UiTheme.Primary, 90);
        btnRefresh.Click += async (s, e) => await LoadDataAsync();
        var btnExcel = UiHelper.CreateToolbarButton("Excel", "excel", UiTheme.Available, 85);
        btnExcel.Click += (s, e) => UiHelper.ExportGridToExcel(_tabs.SelectedTabPageIndex == 0 ? _grdPayments : _grdInvoices, "OdemelerFaturalar");
        var btnPrint = UiHelper.CreateToolbarButton("Fatura Önizle / PDF", "pdf", UiTheme.Occupied, 145);
        btnPrint.Click += async (s, e) => await PrintInvoiceAsync();
        var btnDel = UiHelper.CreateToolbarButton("Sil", "delete", UiTheme.Occupied, 80);
        btnDel.Click += async (s, e) => await DeletePaymentAsync();
        var btnAdd = UiHelper.CreateToolbarButton("Ödeme Al", "add", UiTheme.Available, 110);
        btnAdd.Click += async (s, e) => await AddPaymentAsync();

        actions.Controls.AddRange(new Control[] { btnRefresh, btnExcel, btnPrint, btnDel, btnAdd });

        var summaryBar = new PanelControl { Dock = DockStyle.Top, Height = 36, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder, Padding = new Padding(16, 6, 16, 4) };
        _lblTotal.Appearance.Font = UiTheme.SubHeadingFont(10f);
        _lblTotal.Appearance.ForeColor = UiTheme.Available;
        _lblTotal.Dock = DockStyle.Left;
        summaryBar.Controls.Add(_lblTotal);

        var t1 = new XtraTabPage { Text = "Tahsilat ve Ödemeler" };
        _grdPayments.MainView = _vwPayments;
        UiHelper.ConfigureStandardGrid(_grdPayments, _vwPayments, "Odemeler");
        t1.Controls.Add(_grdPayments);

        var t2 = new XtraTabPage { Text = "Kesilen Faturalar" };
        _grdInvoices.MainView = _vwInvoices;
        UiHelper.ConfigureStandardGrid(_grdInvoices, _vwInvoices, "Faturalar");
        _vwInvoices.DoubleClick += async (s, e) => await PrintInvoiceAsync();
        t2.Controls.Add(_grdInvoices);

        _tabs.TabPages.AddRange(new[] { t1, t2 });

        var body = new PanelControl { Dock = DockStyle.Fill, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder, Padding = new Padding(12, 0, 12, 12) };
        body.Controls.Add(_tabs);
        body.Controls.Add(summaryBar);

        Controls.Add(body);
        Controls.Add(header);

        Load += async (s, e) => await LoadDataAsync();
    }

    public async Task LoadDataAsync()
    {
        var payments = await _services.Payments.GetAllPaymentsAsync();
        var invoices = await _services.Payments.GetInvoicesAsync();

        var totalCollected = payments.Sum(p => p.PaymentType == Entities.Enums.PaymentType.Refund ? -p.Amount : p.Amount);
        _lblTotal.Text = $"Toplam Tahsilat: {totalCollected:N2} ₺   •   Ödeme Kaydı: {payments.Count}   •   Kesilen Fatura: {invoices.Count}";

        _grdPayments.DataSource = payments;
        _vwPayments.PopulateColumns();
        foreach (var f in new[] { "Id", "ReservationId", "Method", "PaymentType" })
            if (_vwPayments.Columns[f] != null) _vwPayments.Columns[f].Visible = false;
        SetCol(_vwPayments, "PaymentDate", "Tarih", 120);
        SetCol(_vwPayments, "ReservationCode", "Rez. Kodu", 125);
        SetCol(_vwPayments, "RoomNumber", "Oda", 65);
        SetCol(_vwPayments, "GuestName", "Misafir", 155);
        SetCol(_vwPayments, "Amount", "Tutar", 115);
        SetCol(_vwPayments, "MethodDisplay", "Yöntem", 110);
        SetCol(_vwPayments, "PaymentTypeDisplay", "Tür", 115);
        SetCol(_vwPayments, "ReferenceNo", "Referans No", 130);
        SetCol(_vwPayments, "Description", "Açıklama", 200);
        SetCol(_vwPayments, "ReceivedByName", "Alan Personel", 130);
        if (_vwPayments.Columns["PaymentDate"] != null) UiHelper.SetDateFormat(_vwPayments.Columns["PaymentDate"], true);
        if (_vwPayments.Columns["Amount"] != null)
        {
            UiHelper.SetCurrencyFormat(_vwPayments.Columns["Amount"]);
            _vwPayments.Columns["Amount"].Summary.Clear();
            _vwPayments.Columns["Amount"].Summary.Add(DevExpress.Data.SummaryItemType.Sum, "Amount", "Toplam: {0:N2} ₺");
        }

        _grdInvoices.DataSource = invoices.Select(i => new
        {
            i.Id,
            i.ReservationId,
            i.InvoiceNumber,
            i.IssueDate,
            GuestName = i.Guest?.FullName ?? "",
            RoomNumber = i.Reservation?.Room?.RoomNumber ?? "",
            i.SubTotal,
            i.VatAmount,
            i.DiscountAmount,
            i.TotalAmount,
            i.PaidAmount,
            i.Balance,
            i.Notes
        }).ToList();
        _vwInvoices.PopulateColumns();
        foreach (var f in new[] { "Id", "ReservationId" })
            if (_vwInvoices.Columns[f] != null) _vwInvoices.Columns[f].Visible = false;
        SetCol(_vwInvoices, "InvoiceNumber", "Fatura No", 130);
        SetCol(_vwInvoices, "IssueDate", "Tarih", 120);
        SetCol(_vwInvoices, "GuestName", "Misafir", 160);
        SetCol(_vwInvoices, "RoomNumber", "Oda", 65);
        SetCol(_vwInvoices, "SubTotal", "Ara Toplam", 105);
        SetCol(_vwInvoices, "VatAmount", "KDV", 95);
        SetCol(_vwInvoices, "DiscountAmount", "İndirim", 95);
        SetCol(_vwInvoices, "TotalAmount", "Genel Toplam", 115);
        SetCol(_vwInvoices, "PaidAmount", "Ödenen", 110);
        SetCol(_vwInvoices, "Balance", "Kalan", 105);
        SetCol(_vwInvoices, "Notes", "Notlar", 180);
        if (_vwInvoices.Columns["IssueDate"] != null) UiHelper.SetDateFormat(_vwInvoices.Columns["IssueDate"], true);
        foreach (var f in new[] { "SubTotal", "VatAmount", "DiscountAmount", "TotalAmount", "PaidAmount", "Balance" })
            if (_vwInvoices.Columns[f] != null) UiHelper.SetCurrencyFormat(_vwInvoices.Columns[f]);
    }

    private async Task AddPaymentAsync()
    {
        using var frm = new PaymentAddForm(_services);
        if (frm.ShowDialog(this) == DialogResult.OK) await LoadDataAsync();
    }

    private async Task DeletePaymentAsync()
    {
        if (_tabs.SelectedTabPageIndex != 0) { UiHelper.ShowWarning("Faturalar silinemez; yalnızca taslak/açık rezervasyon ödemeleri silinebilir."); return; }
        if (_vwPayments.GetFocusedRow() is not PaymentListDto dto) return;
        if (!UiHelper.Confirm($"{dto.ReferenceNo} ({dto.Amount:N2} ₺) ödeme kaydını silmek istediğinize emin misiniz?")) return;
        var res = await _services.Payments.DeletePaymentAsync(dto.Id);
        if (!res.Success) UiHelper.ShowWarning(res.Message); else await LoadDataAsync();
    }

    private async Task PrintInvoiceAsync()
    {
        int resId = 0;
        if (_tabs.SelectedTabPageIndex == 0 && _vwPayments.GetFocusedRow() is PaymentListDto p)
            resId = p.ReservationId;
        else if (_tabs.SelectedTabPageIndex == 1 && _vwInvoices.GetFocusedRowCellValue("ReservationId") is int rid)
            resId = rid;

        if (resId <= 0) { UiHelper.ShowWarning("Lütfen listeden bir ödeme veya fatura seçiniz."); return; }
        var dto = await _services.Payments.BuildInvoicePrintDtoAsync(resId);
        if (dto == null) return;
        var report = ReportBuilder.BuildInvoiceReport(dto);
        new ReportPrintTool(report).ShowPreviewDialog();
    }

    private static void SetCol(GridView vw, string field, string caption, int width)
    {
        if (vw.Columns[field] == null) return;
        vw.Columns[field].Caption = caption;
        vw.Columns[field].Width = width;
    }
}
