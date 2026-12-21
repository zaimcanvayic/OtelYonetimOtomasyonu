using System.Drawing;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using OtelYonetim.Entities.DTOs;
using OtelYonetim.Entities.Enums;
using OtelYonetim.Services;
using OtelYonetim.UI.Forms;
using OtelYonetim.UI.Helpers;

namespace OtelYonetim.UI.Controls;

public class GuestsControl : XtraUserControl
{
    private readonly AppServices _services;
    private readonly GridControl _grdGuests = new() { Dock = DockStyle.Fill };
    private readonly GridView _vwGuests = new();
    private readonly GridControl _grdHistory = new() { Dock = DockStyle.Fill };
    private readonly GridView _vwHistory = new();
    private readonly TextEdit _txtSearch = new();
    private readonly LabelControl _lblHistoryTitle = new();

    // 4 Üst Özet (KPI) Kartı
    private readonly LabelControl _valTotalGuests = new();
    private readonly LabelControl _valVipGuests = new();
    private readonly LabelControl _valTotalRevenue = new();
    private readonly LabelControl _valActiveStays = new();

    public GuestsControl(AppServices services)
    {
        _services = services;
        Dock = DockStyle.Fill;
        BackColor = UiTheme.PageBg;

        var header = UiHelper.CreateModuleHeader(
            "Müşteri Yönetimi",
            "Misafir kayıtları, TC/pasaport arama, VIP yönetimi ve geçmiş konaklamalar",
            "guests",
            UiTheme.Indigo,
            out var actions);

        var btnRefresh = UiHelper.CreateToolbarButton("Yenile", "refresh", UiTheme.Maintenance, 95);
        btnRefresh.Click += async (s, e) => await LoadDataAsync();
        var btnExcel = UiHelper.CreateToolbarButton("Excel", "excel", UiTheme.Emerald, 92);
        btnExcel.Click += (s, e) => UiHelper.ExportGridToExcel(_grdGuests, "Musteriler");
        var btnDel = UiHelper.CreateToolbarButton("Sil", "delete", UiTheme.Rose, 82);
        btnDel.Click += async (s, e) => await DeleteSelectedAsync();
        var btnEdit = UiHelper.CreateToolbarButton("Düzenle", "edit", UiTheme.Amber, 98);
        btnEdit.Click += async (s, e) => await EditSelectedAsync();
        var btnAdd = UiHelper.CreateToolbarButton("Yeni Müşteri", "add", UiTheme.Primary, 128);
        btnAdd.Click += async (s, e) => await AddNewAsync();

        actions.Controls.AddRange(new Control[] { btnRefresh, btnExcel, btnDel, btnEdit, btnAdd });

        // Ana İçerik (#F8FAFC arka plan üzerinde ferah kart düzeni)
        var body = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.PageBg,
            Padding = new Padding(18, 0, 18, 16)
        };

        // 1. Üst Özet KPI Kartları (4 Adet)
        var kpiRow = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 92,
            ColumnCount = 4,
            RowCount = 1,
            BackColor = UiTheme.PageBg,
            Margin = new Padding(0, 0, 0, 10)
        };
        for (int i = 0; i < 4; i++) kpiRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
        kpiRow.Controls.Add(CreateKpiCard("TOPLAM MÜŞTERİ", _valTotalGuests, "Kayıtlı misafir profili", UiTheme.Primary, "guests"), 0, 0);
        kpiRow.Controls.Add(CreateKpiCard("VIP MİSAFİR", _valVipGuests, "Öncelikli özel misafirler", UiTheme.Amber, "star"), 1, 0);
        kpiRow.Controls.Add(CreateKpiCard("TOPLAM GELİR", _valTotalRevenue, "Müşteri bazlı tahsilat", UiTheme.Emerald, "payments"), 2, 0);
        kpiRow.Controls.Add(CreateKpiCard("AKTİF KONAKLAMA", _valActiveStays, "Şu an otelde konaklayan", UiTheme.Indigo, "frontdesk"), 3, 0);

        // 2. Arama Çubuğu Kartı
        var searchCard = new SaaSCardPanel
        {
            Dock = DockStyle.Top,
            Height = 56,
            CornerRadius = 10,
            Padding = new Padding(14, 10, 14, 10),
            Margin = new Padding(0, 6, 0, 8)
        };
        var picSearch = new PictureEdit
        {
            Dock = DockStyle.Left,
            Width = 24,
            Properties = { ShowMenu = false, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder, SizeMode = DevExpress.XtraEditors.Controls.PictureSizeMode.Squeeze },
            BackColor = Color.Transparent
        };
        picSearch.SvgImage = SvgIconHelper.Get("search", "#64748B");

        _txtSearch.Dock = DockStyle.Fill;
        _txtSearch.Properties.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        _txtSearch.Properties.NullValuePrompt = "Ad soyad, T.C. kimlik / pasaport, telefon, e-posta veya şehir ile anlık ara...";
        _txtSearch.Properties.Appearance.Font = new Font("Segoe UI", 10f);
        _txtSearch.EditValueChanged += async (s, e) => await LoadDataAsync();
        searchCard.Controls.Add(_txtSearch);
        searchCard.Controls.Add(picSearch);

        // 3. Ana Tablo + Alt Konaklama Geçmişi Kartları
        var split = new SplitContainerControl
        {
            Dock = DockStyle.Fill,
            Horizontal = false,
            SplitterPosition = 320,
            BackColor = UiTheme.PageBg
        };
        split.Panel1.Padding = new Padding(0, 8, 0, 5);
        split.Panel2.Padding = new Padding(0, 5, 0, 0);

        var guestsCard = new SaaSCardPanel { Dock = DockStyle.Fill, CornerRadius = 12, Padding = new Padding(12) };
        _grdGuests.MainView = _vwGuests;
        UiHelper.ConfigureStandardGrid(_grdGuests, _vwGuests, "Musteriler");
        _vwGuests.FocusedRowChanged += async (s, e) => await LoadHistoryAsync();
        _vwGuests.DoubleClick += async (s, e) => await EditSelectedAsync();

        // VIP sütunu için altın yıldız rozeti
        _vwGuests.CustomDrawCell += (s, e) =>
        {
            if (e.Column.FieldName == "IsVip" && e.RowHandle >= 0)
            {
                bool isVip = e.CellValue is bool b && b;
                if (isVip)
                    UiHelper.DrawPillBadge(e, "★ VIP", Color.FromArgb(254, 243, 199), Color.FromArgb(180, 83, 9), drawBorder: true);
                else
                    UiHelper.DrawPillBadge(e, "Standart", Color.FromArgb(241, 245, 249), Color.FromArgb(100, 116, 139));
            }
        };
        guestsCard.Controls.Add(_grdGuests);
        split.Panel1.Controls.Add(guestsCard);

        var historyCard = new SaaSCardPanel { Dock = DockStyle.Fill, CornerRadius = 12, Padding = new Padding(12, 10, 12, 12) };
        _lblHistoryTitle.Text = "Seçili Müşterinin Konaklama Geçmişi";
        _lblHistoryTitle.Dock = DockStyle.Top;
        _lblHistoryTitle.Height = 28;
        _lblHistoryTitle.Appearance.Font = new Font("Segoe UI Semibold", 10.25f, FontStyle.Bold);
        _lblHistoryTitle.Appearance.ForeColor = UiTheme.TextPrimary;

        _grdHistory.MainView = _vwHistory;
        UiHelper.ConfigureStandardGrid(_grdHistory, _vwHistory, "KonaklamaGecmisi");
        _vwHistory.OptionsView.ShowGroupPanel = false;
        _vwHistory.OptionsView.ShowAutoFilterRow = false;
        UiHelper.AttachStatusBadge(_vwHistory, "StatusDisplay", UiHelper.GetStatusBadgeColors);

        historyCard.Controls.Add(_grdHistory);
        historyCard.Controls.Add(_lblHistoryTitle);
        split.Panel2.Controls.Add(historyCard);

        body.Controls.Add(split);
        body.Controls.Add(searchCard);
        body.Controls.Add(kpiRow);

        Controls.Add(body);
        Controls.Add(header);

        Load += async (s, e) => await LoadDataAsync();
    }

    private static Control CreateKpiCard(string title, LabelControl valueLbl, string sub, Color accent, string icon)
    {
        var card = new SaaSCardPanel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 10, 4),
            Padding = new Padding(14, 10, 14, 10),
            CornerRadius = 10,
            TopAccentColor = accent
        };

        var iconBox = new SaaSCardPanel
        {
            Bounds = new Rectangle(card.Width - 48, 16, 36, 36),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            CornerRadius = 9,
            CardBackColor = Color.FromArgb(24, accent),
            BorderColor = Color.FromArgb(40, accent),
            Padding = new Padding(7)
        };
        var pic = new PictureEdit
        {
            Dock = DockStyle.Fill,
            Properties = { ShowMenu = false, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder, SizeMode = DevExpress.XtraEditors.Controls.PictureSizeMode.Squeeze },
            BackColor = Color.Transparent
        };
        pic.SvgImage = SvgIconHelper.Get(icon, ColorTranslator.ToHtml(accent));
        iconBox.Controls.Add(pic);

        var lblTitle = new LabelControl
        {
            Text = title,
            Location = new Point(14, 12),
            Appearance = { Font = new Font("Segoe UI Semibold", 7.75f, FontStyle.Bold), ForeColor = UiTheme.TextSecondary }
        };

        valueLbl.Text = "—";
        valueLbl.Location = new Point(14, 30);
        valueLbl.Appearance.Font = new Font("Segoe UI Semibold", 16f, FontStyle.Bold);
        valueLbl.Appearance.ForeColor = UiTheme.TextPrimary;

        var lblSub = new LabelControl
        {
            Text = sub,
            Location = new Point(14, 62),
            Appearance = { Font = new Font("Segoe UI", 8f), ForeColor = UiTheme.TextSecondary }
        };

        card.Controls.AddRange(new Control[] { iconBox, lblTitle, valueLbl, lblSub });
        return card;
    }

    public async Task LoadDataAsync()
    {
        var list = await _services.Guests.GetGuestsAsync(_txtSearch.Text);
        var activeRes = await _services.Reservations.GetReservationsAsync(status: ReservationStatus.CheckedIn);

        _valTotalGuests.Text = list.Count.ToString();
        _valVipGuests.Text = list.Count(g => g.IsVip).ToString();
        _valTotalRevenue.Text = $"{list.Sum(g => g.TotalSpent):N0} ₺";
        _valActiveStays.Text = activeRes.Count.ToString();

        _grdGuests.DataSource = list;
        _vwGuests.PopulateColumns();
        foreach (var f in new[] { "Id", "FirstName", "LastName" })
            if (_vwGuests.Columns[f] != null) _vwGuests.Columns[f].Visible = false;

        SetCol(_vwGuests, "FullName", "Ad Soyad", 165);
        SetCol(_vwGuests, "IdentityNumber", "TC / Pasaport", 120);
        SetCol(_vwGuests, "Phone", "Telefon", 125);
        SetCol(_vwGuests, "Email", "E-posta", 170);
        SetCol(_vwGuests, "City", "Şehir", 95);
        SetCol(_vwGuests, "Nationality", "Uyruk", 75);
        SetCol(_vwGuests, "IsVip", "Üyelik", 92);
        SetCol(_vwGuests, "TotalStays", "Konaklama", 85);
        SetCol(_vwGuests, "TotalSpent", "Toplam Harcama", 130);
        SetCol(_vwGuests, "LastStayDate", "Son Geliş", 95);
        SetCol(_vwGuests, "Notes", "Notlar", 180);

        if (_vwGuests.Columns["FullName"] != null)
        {
            _vwGuests.Columns["FullName"].AppearanceCell.Font = new Font("Segoe UI Semibold", 9.25f, FontStyle.Bold);
            _vwGuests.Columns["FullName"].AppearanceCell.Options.UseFont = true;
        }
        if (_vwGuests.Columns["TotalSpent"] != null) UiHelper.SetCurrencyFormat(_vwGuests.Columns["TotalSpent"]);
        if (_vwGuests.Columns["LastStayDate"] != null) UiHelper.SetDateFormat(_vwGuests.Columns["LastStayDate"]);

        await LoadHistoryAsync();
    }

    private async Task LoadHistoryAsync()
    {
        if (_vwGuests.GetFocusedRow() is not GuestListDto g)
        {
            _lblHistoryTitle.Text = "Seçili Müşterinin Konaklama Geçmişi";
            _grdHistory.DataSource = null;
            return;
        }
        _lblHistoryTitle.Text = $"{g.FullName} — Konaklama Geçmişi ({g.TotalStays} kayıt)";
        var hist = await _services.Guests.GetGuestStayHistoryAsync(g.Id);
        _grdHistory.DataSource = hist;
        _vwHistory.PopulateColumns();
        foreach (DevExpress.XtraGrid.Columns.GridColumn col in _vwHistory.Columns) col.Visible = false;

        ShowCol(_vwHistory, "ReservationCode", "Rez. Kodu", 125, 0);
        ShowCol(_vwHistory, "RoomNumber", "Oda", 65, 1);
        ShowCol(_vwHistory, "RoomTypeName", "Oda Tipi", 90, 2);
        ShowCol(_vwHistory, "CheckInDate", "Giriş", 95, 3);
        ShowCol(_vwHistory, "CheckOutDate", "Çıkış", 95, 4);
        ShowCol(_vwHistory, "Nights", "Gece", 55, 5);
        ShowCol(_vwHistory, "BoardTypeDisplay", "Pansiyon", 115, 6);
        ShowCol(_vwHistory, "TotalCharges", "Toplam", 115, 7);
        ShowCol(_vwHistory, "TotalPaid", "Ödenen", 115, 8);
        ShowCol(_vwHistory, "Balance", "Kalan", 110, 9);
        ShowCol(_vwHistory, "StatusDisplay", "Durum", 130, 10);

        if (_vwHistory.Columns["CheckInDate"] != null) UiHelper.SetDateFormat(_vwHistory.Columns["CheckInDate"]);
        if (_vwHistory.Columns["CheckOutDate"] != null) UiHelper.SetDateFormat(_vwHistory.Columns["CheckOutDate"]);
        foreach (var f in new[] { "TotalCharges", "TotalPaid", "Balance" })
            if (_vwHistory.Columns[f] != null) UiHelper.SetCurrencyFormat(_vwHistory.Columns[f]);
    }

    private async Task AddNewAsync()
    {
        using var frm = new GuestEditForm(_services);
        if (frm.ShowDialog(this) == DialogResult.OK) await LoadDataAsync();
    }

    private async Task EditSelectedAsync()
    {
        if (_vwGuests.GetFocusedRow() is not GuestListDto dto) { UiHelper.ShowWarning("Lütfen bir müşteri seçiniz."); return; }
        var entity = await _services.Guests.GetByIdAsync(dto.Id);
        if (entity == null) return;
        using var frm = new GuestEditForm(_services, entity);
        if (frm.ShowDialog(this) == DialogResult.OK) await LoadDataAsync();
    }

    private async Task DeleteSelectedAsync()
    {
        if (_vwGuests.GetFocusedRow() is not GuestListDto dto) return;
        if (!UiHelper.Confirm($"'{dto.FullName}' müşterisini silmek istediğinize emin misiniz?")) return;
        var res = await _services.Guests.DeleteGuestAsync(dto.Id);
        if (!res.Success) UiHelper.ShowWarning(res.Message); else await LoadDataAsync();
    }

    private static void SetCol(GridView vw, string field, string caption, int width)
    {
        if (vw.Columns[field] == null) return;
        vw.Columns[field].Caption = caption;
        vw.Columns[field].Width = width;
    }

    private static void ShowCol(GridView vw, string field, string caption, int width, int idx)
    {
        var c = vw.Columns[field];
        if (c == null) return;
        c.Visible = true;
        c.Caption = caption;
        c.Width = width;
        c.VisibleIndex = idx;
    }
}
