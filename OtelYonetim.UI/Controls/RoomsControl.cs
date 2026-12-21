using System.Drawing;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTab;
using OtelYonetim.Entities.DTOs;
using OtelYonetim.Entities.Enums;
using OtelYonetim.Entities.Models;
using OtelYonetim.Services;
using OtelYonetim.Services.Helpers;
using OtelYonetim.UI.Forms;
using OtelYonetim.UI.Helpers;

namespace OtelYonetim.UI.Controls;

public class RoomsControl : XtraUserControl
{
    private readonly AppServices _services;
    private readonly XtraTabControl _tabs = new() { Dock = DockStyle.Fill };
    private readonly TileControl _tileControl = new() { Dock = DockStyle.Fill };
    private readonly GridControl _grdRooms = new() { Dock = DockStyle.Fill };
    private readonly GridView _vwRooms = new();
    private readonly GridControl _grdTypes = new() { Dock = DockStyle.Fill };
    private readonly GridView _vwTypes = new();
    private List<RoomListDto> _rooms = new();
    private List<RoomType> _types = new();

    public RoomsControl(AppServices services)
    {
        _services = services;
        Dock = DockStyle.Fill;

        var header = UiHelper.CreateModuleHeader(
            "Oda ve Oda Tipi Yönetimi",
            "Kat bazlı canlı durum kutucukları, oda listesi ve oda tipi tanımları",
            "rooms",
            UiTheme.Teal,
            out var actions);

        var btnRefresh = UiHelper.CreateToolbarButton("Yenile", "refresh", UiTheme.Primary, 95);
        btnRefresh.Click += async (s, e) => await LoadDataAsync();
        var btnExcel = UiHelper.CreateToolbarButton("Excel", "excel", UiTheme.Available, 90);
        btnExcel.Click += (s, e) => UiHelper.ExportGridToExcel(_grdRooms, "Odalar");
        var btnDel = UiHelper.CreateToolbarButton("Sil", "delete", UiTheme.Occupied, 80);
        btnDel.Click += async (s, e) => await DeleteSelectedAsync();
        var btnEdit = UiHelper.CreateToolbarButton("Düzenle", "edit", UiTheme.Amber, 95);
        btnEdit.Click += async (s, e) => await EditSelectedAsync();
        var btnAdd = UiHelper.CreateToolbarButton("Yeni Ekle", "add", UiTheme.Available, 105);
        btnAdd.Click += async (s, e) => await AddNewAsync();

        var isAdminOrRec = AppSession.IsAdmin || AppSession.IsReception;
        actions.Controls.Add(btnRefresh);
        actions.Controls.Add(btnExcel);
        if (AppSession.IsAdmin) actions.Controls.Add(btnDel);
        if (isAdminOrRec) actions.Controls.Add(btnEdit);
        if (AppSession.IsAdmin) actions.Controls.Add(btnAdd);

        // Renk açıklaması (Legend strip)
        var legend = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 32,
            Padding = new Padding(16, 4, 16, 4),
            FlowDirection = FlowDirection.LeftToRight
        };
        legend.Controls.Add(CreateLegendBadge("Boş", UiTheme.Available));
        legend.Controls.Add(CreateLegendBadge("Dolu", UiTheme.Occupied));
        legend.Controls.Add(CreateLegendBadge("Kirli", UiTheme.Dirty));
        legend.Controls.Add(CreateLegendBadge("Bakımda", UiTheme.Maintenance));
        legend.Controls.Add(new LabelControl
        {
            Text = "   •   İpucu: Kat görünümünde bir odaya çift tıklayarak düzenleyebilir veya sağ tıklayarak durum değiştirebilirsiniz.",
            Appearance = { Font = UiTheme.BodyFont(8.5f), ForeColor = Color.Gray },
            Margin = new Padding(6, 4, 0, 0)
        });

        // Tab 1: Kat Bazlı TileControl
        var tabTiles = new XtraTabPage { Text = "Kat Bazlı Görünüm (Durum Kutucukları)" };
        _tileControl.Orientation = Orientation.Vertical;
        _tileControl.ItemSize = 138;
        _tileControl.IndentBetweenGroups = 24;
        _tileControl.IndentBetweenItems = 10;
        _tileControl.ScrollMode = TileControlScrollMode.ScrollBar;
        _tileControl.AllowDrag = false;
        _tileControl.Padding = new Padding(14);
        tabTiles.Controls.Add(_tileControl);

        // Tab 2: Oda Listesi Grid
        var tabGrid = new XtraTabPage { Text = "Oda Listesi (Tablo)" };
        _grdRooms.MainView = _vwRooms;
        UiHelper.ConfigureStandardGrid(_grdRooms, _vwRooms, "OdaListesi");
        UiHelper.AttachStatusBadge(_vwRooms, "StatusDisplay", UiHelper.GetStatusBadgeColors);
        _vwRooms.DoubleClick += async (s, e) => { if (AppSession.IsAdmin || AppSession.IsReception) await EditSelectedAsync(); };
        tabGrid.Controls.Add(_grdRooms);

        // Tab 3: Oda Tipleri Grid
        var tabTypes = new XtraTabPage { Text = "Oda Tipleri (Tek / Çift / Suit / Aile)" };
        _grdTypes.MainView = _vwTypes;
        UiHelper.ConfigureStandardGrid(_grdTypes, _vwTypes, "OdaTipleri");
        _vwTypes.DoubleClick += async (s, e) => { if (AppSession.IsAdmin) await EditSelectedAsync(); };
        tabTypes.Controls.Add(_grdTypes);

        _tabs.TabPages.Add(tabTiles);
        _tabs.TabPages.Add(tabGrid);
        _tabs.TabPages.Add(tabTypes);

        var body = new PanelControl
        {
            Dock = DockStyle.Fill,
            BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder,
            Padding = new Padding(12, 0, 12, 12)
        };
        body.Controls.Add(_tabs);
        body.Controls.Add(legend);

        Controls.Add(body);
        Controls.Add(header);

        Load += async (s, e) => await LoadDataAsync();
    }

    private static Control CreateLegendBadge(string text, Color color)
    {
        var pnl = new PanelControl
        {
            Size = new Size(92, 22),
            BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder,
            Margin = new Padding(0, 0, 8, 0)
        };
        var dot = new Panel
        {
            Location = new Point(2, 4),
            Size = new Size(14, 14),
            BackColor = color
        };
        var lbl = new LabelControl
        {
            Text = text,
            Location = new Point(22, 3),
            Appearance = { Font = UiTheme.SubHeadingFont(8.75f), ForeColor = color }
        };
        pnl.Controls.AddRange(new Control[] { dot, lbl });
        return pnl;
    }

    public async Task LoadDataAsync()
    {
        _types = await _services.Rooms.GetRoomTypesAsync();
        _rooms = await _services.Rooms.GetRoomsAsync();

        BuildTiles();
        BindRoomsGrid();
        BindTypesGrid();
    }

    private void BuildTiles()
    {
        _tileControl.Groups.Clear();
        foreach (var floorGroup in _rooms.GroupBy(r => r.Floor).OrderBy(g => g.Key))
        {
            var tg = new TileGroup { Text = $"{floorGroup.Key}. Kat  ({floorGroup.Count()} Oda — {floorGroup.Count(x => x.Status == RoomStatus.Available)} Boş)" };
            foreach (var r in floorGroup.OrderBy(x => x.RoomNumber))
            {
                var bg = UiTheme.ForRoomStatus(r.Status);
                var item = new TileItem
                {
                    ItemSize = TileItemSize.Wide,
                    Tag = r
                };
                item.AppearanceItem.Normal.BackColor = bg;
                item.AppearanceItem.Normal.BorderColor = ControlPaint.Dark(bg, 0.1f);
                item.AppearanceItem.Normal.ForeColor = Color.White;
                item.AppearanceItem.Hovered.BackColor = ControlPaint.Light(bg, 0.15f);

                item.Elements.Add(new TileItemElement
                {
                    Text = r.RoomNumber,
                    TextAlignment = TileItemContentAlignment.TopLeft,
                    Appearance = { Normal = { Font = new Font("Segoe UI Semibold", 18f, FontStyle.Bold), ForeColor = Color.White } }
                });
                item.Elements.Add(new TileItemElement
                {
                    Text = r.StatusDisplay.ToUpperInvariant(),
                    TextAlignment = TileItemContentAlignment.TopRight,
                    Appearance = { Normal = { Font = new Font("Segoe UI Semibold", 7.75f, FontStyle.Bold), ForeColor = Color.White } }
                });
                var guestLine = string.IsNullOrWhiteSpace(r.CurrentGuestName) ? $"{r.RoomTypeName} • {r.Capacity} Kişi" : r.CurrentGuestName;
                item.Elements.Add(new TileItemElement
                {
                    Text = guestLine,
                    TextAlignment = TileItemContentAlignment.MiddleLeft,
                    Appearance = { Normal = { Font = new Font("Segoe UI", 9.25f), ForeColor = Color.White } }
                });
                item.Elements.Add(new TileItemElement
                {
                    Text = $"{r.NightlyPrice:N0} ₺ / gece",
                    TextAlignment = TileItemContentAlignment.BottomLeft,
                    Appearance = { Normal = { Font = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold), ForeColor = Color.FromArgb(240, 240, 240) } }
                });

                item.ItemClick += (s, e) => ShowRoomContextMenu(r, Cursor.Position);
                tg.Items.Add(item);
            }
            _tileControl.Groups.Add(tg);
        }
    }

    private void ShowRoomContextMenu(RoomListDto room, Point screenPos)
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add($"Oda {room.RoomNumber} ({room.RoomTypeName}) — {room.StatusDisplay}").Enabled = false;
        menu.Items.Add(new ToolStripSeparator());

        if (room.Status != RoomStatus.Occupied)
        {
            foreach (RoomStatus st in new[] { RoomStatus.Available, RoomStatus.Dirty, RoomStatus.Maintenance })
            {
                var target = st;
                var mi = menu.Items.Add($"Durumu Yap: {st.ToTurkish()}");
                mi.Click += async (s, e) =>
                {
                    var res = await _services.Rooms.UpdateRoomStatusAsync(room.Id, target);
                    if (!res.Success) UiHelper.ShowWarning(res.Message);
                    else await LoadDataAsync();
                };
            }
            menu.Items.Add(new ToolStripSeparator());
        }

        if (AppSession.IsAdmin || AppSession.IsReception)
        {
            var miRes = menu.Items.Add("Bu Odaya Rezervasyon Yap");
            miRes.Click += async (s, e) =>
            {
                using var frm = new ReservationEditForm(_services, defaultRoomId: room.Id);
                if (frm.ShowDialog(this) == DialogResult.OK) await LoadDataAsync();
            };

            var miEdit = menu.Items.Add("Oda Bilgilerini Düzenle");
            miEdit.Click += async (s, e) => await OpenEditRoomAsync(room);
        }

        menu.Show(screenPos);
    }

    private void BindRoomsGrid()
    {
        _grdRooms.DataSource = _rooms;
        _vwRooms.PopulateColumns();
        HideCol(_vwRooms, "Id", "RoomTypeId", "Status", "ColorHex");
        SetCol(_vwRooms, "RoomNumber", "Oda No", 80);
        SetCol(_vwRooms, "Floor", "Kat", 55);
        SetCol(_vwRooms, "RoomTypeName", "Oda Tipi", 100);
        SetCol(_vwRooms, "Capacity", "Kapasite", 75);
        SetCol(_vwRooms, "NightlyPrice", "Gecelik Fiyat", 110);
        SetCol(_vwRooms, "StatusDisplay", "Durum", 95);
        SetCol(_vwRooms, "CurrentGuestName", "Mevcut Misafir", 160);
        SetCol(_vwRooms, "Features", "Özellikler", 240);
        SetCol(_vwRooms, "IsActive", "Aktif", 60);
        SetCol(_vwRooms, "Notes", "Notlar", 160);
        if (_vwRooms.Columns["NightlyPrice"] != null) UiHelper.SetCurrencyFormat(_vwRooms.Columns["NightlyPrice"]);
    }

    private void BindTypesGrid()
    {
        _grdTypes.DataSource = _types;
        _vwTypes.PopulateColumns();
        HideCol(_vwTypes, "Id", "Rooms", "ColorHex");
        SetCol(_vwTypes, "Code", "Kod", 80);
        SetCol(_vwTypes, "Name", "Oda Tipi", 120);
        SetCol(_vwTypes, "BasePrice", "Taban Fiyat", 115);
        SetCol(_vwTypes, "DefaultCapacity", "Kapasite", 80);
        SetCol(_vwTypes, "AreaSqm", "Alan (m²)", 80);
        SetCol(_vwTypes, "BedInfo", "Yatak Bilgisi", 190);
        SetCol(_vwTypes, "Amenities", "Olanaklar", 260);
        SetCol(_vwTypes, "Description", "Açıklama", 220);
        if (_vwTypes.Columns["BasePrice"] != null) UiHelper.SetCurrencyFormat(_vwTypes.Columns["BasePrice"]);
    }

    private async Task AddNewAsync()
    {
        if (_tabs.SelectedTabPageIndex == 2)
        {
            using var frm = new RoomTypeEditForm(_services);
            if (frm.ShowDialog(this) == DialogResult.OK) await LoadDataAsync();
        }
        else
        {
            using var frm = new RoomEditForm(_services, _types);
            if (frm.ShowDialog(this) == DialogResult.OK) await LoadDataAsync();
        }
    }

    private async Task EditSelectedAsync()
    {
        if (_tabs.SelectedTabPageIndex == 2)
        {
            if (_vwTypes.GetFocusedRow() is not RoomType rt) { UiHelper.ShowWarning("Lütfen bir oda tipi seçiniz."); return; }
            using var frm = new RoomTypeEditForm(_services, rt);
            if (frm.ShowDialog(this) == DialogResult.OK) await LoadDataAsync();
        }
        else
        {
            if (_vwRooms.GetFocusedRow() is not RoomListDto dto) { UiHelper.ShowWarning("Lütfen listeden bir oda seçiniz."); return; }
            await OpenEditRoomAsync(dto);
        }
    }

    private async Task OpenEditRoomAsync(RoomListDto dto)
    {
        var entity = new Room
        {
            Id = dto.Id,
            RoomNumber = dto.RoomNumber,
            Floor = dto.Floor,
            RoomTypeId = dto.RoomTypeId,
            Capacity = dto.Capacity,
            NightlyPrice = dto.NightlyPrice,
            Features = dto.Features,
            Status = dto.Status,
            IsActive = dto.IsActive,
            Notes = dto.Notes
        };
        using var frm = new RoomEditForm(_services, _types, entity);
        if (frm.ShowDialog(this) == DialogResult.OK) await LoadDataAsync();
    }

    private async Task DeleteSelectedAsync()
    {
        if (_tabs.SelectedTabPageIndex == 2)
        {
            if (_vwTypes.GetFocusedRow() is not RoomType rt) return;
            if (!UiHelper.Confirm($"'{rt.Name}' oda tipini silmek istediğinize emin misiniz?")) return;
            var res = await _services.Rooms.DeleteRoomTypeAsync(rt.Id);
            if (!res.Success) UiHelper.ShowWarning(res.Message); else await LoadDataAsync();
        }
        else
        {
            if (_vwRooms.GetFocusedRow() is not RoomListDto dto) return;
            if (!UiHelper.Confirm($"Oda {dto.RoomNumber} kaydını silmek istediğinize emin misiniz?")) return;
            var res = await _services.Rooms.DeleteRoomAsync(dto.Id);
            if (!res.Success) UiHelper.ShowWarning(res.Message); else await LoadDataAsync();
        }
    }

    private static void HideCol(GridView vw, params string[] fields)
    {
        foreach (var f in fields)
            if (vw.Columns[f] != null) vw.Columns[f].Visible = false;
    }

    private static void SetCol(GridView vw, string field, string caption, int width)
    {
        if (vw.Columns[field] == null) return;
        vw.Columns[field].Caption = caption;
        vw.Columns[field].Width = width;
    }
}
