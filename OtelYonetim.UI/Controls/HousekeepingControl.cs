using System.Drawing;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using OtelYonetim.Entities.DTOs;
using OtelYonetim.Entities.Enums;
using OtelYonetim.Entities.Models;
using OtelYonetim.Services;
using OtelYonetim.UI.Helpers;

namespace OtelYonetim.UI.Controls;

public class HousekeepingControl : XtraUserControl
{
    private readonly AppServices _services;
    private readonly GridControl _grd = new() { Dock = DockStyle.Fill };
    private readonly GridView _vw = new();
    private readonly CheckEdit _chkOnlyPending = new() { Text = "Yalnızca bekleyen / temizlenen odaları göster", Checked = true };
    private readonly LookUpEdit _cmbStaff = new();
    private readonly LabelControl _lblStats = new();
    private List<User> _staff = new();

    public HousekeepingControl(AppServices services)
    {
        _services = services;
        Dock = DockStyle.Fill;

        var header = UiHelper.CreateModuleHeader(
            "Housekeeping (Kat Hizmetleri)",
            "Kirli oda takibi, personel atama ve durum akışı: Kirli → Temizleniyor → Hazır",
            "housekeeping",
            UiTheme.Dirty,
            out var actions);

        var btnRefresh = UiHelper.CreateToolbarButton("Yenile", "refresh", UiTheme.Primary, 90);
        btnRefresh.Click += async (s, e) => await LoadDataAsync();
        var btnReady = UiHelper.CreateToolbarButton("Hazır Yap", "check", UiTheme.Available, 105);
        btnReady.Click += async (s, e) => await ChangeStatusAsync(HousekeepingStatus.Ready);
        var btnCleaning = UiHelper.CreateToolbarButton("Temizleniyor", "refresh", UiTheme.Primary, 120);
        btnCleaning.Click += async (s, e) => await ChangeStatusAsync(HousekeepingStatus.Cleaning);
        var btnDirty = UiHelper.CreateToolbarButton("Kirli İşaretle", "cancel", UiTheme.Dirty, 115);
        btnDirty.Click += async (s, e) => await ChangeStatusAsync(HousekeepingStatus.Dirty);
        var btnNew = UiHelper.CreateToolbarButton("Görev Ekle", "add", UiTheme.Amber, 105);
        btnNew.Click += async (s, e) => await CreateTaskDialogAsync();

        actions.Controls.AddRange(new Control[] { btnRefresh, btnReady, btnCleaning, btnDirty, btnNew });

        // Atama ve filtre çubuğu
        var toolBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 42,
            Padding = new Padding(14, 7, 14, 4),
            FlowDirection = FlowDirection.LeftToRight
        };
        _cmbStaff.Width = 190;
        _cmbStaff.Properties.NullText = "Personel seçiniz";
        var btnAssign = new SimpleButton { Text = "Seçili Odaya Ata", Width = 130, Height = 26 };
        btnAssign.Click += async (s, e) => await AssignSelectedAsync();

        _chkOnlyPending.Width = 280;
        _chkOnlyPending.CheckedChanged += async (s, e) => await LoadDataAsync();

        _lblStats.Margin = new Padding(16, 5, 0, 0);
        _lblStats.Appearance.Font = UiTheme.SubHeadingFont(9f);

        toolBar.Controls.Add(new LabelControl { Text = "Personel:", Margin = new Padding(0, 5, 6, 0) });
        toolBar.Controls.Add(_cmbStaff);
        toolBar.Controls.Add(btnAssign);
        toolBar.Controls.Add(_chkOnlyPending);
        toolBar.Controls.Add(_lblStats);

        _grd.MainView = _vw;
        UiHelper.ConfigureStandardGrid(_grd, _vw, "HousekeepingGorevleri");
        UiHelper.AttachStatusBadge(_vw, "StatusDisplay", UiHelper.GetStatusBadgeColors);
        UiHelper.AttachStatusBadge(_vw, "RoomStatusDisplay", UiHelper.GetStatusBadgeColors);

        var body = new PanelControl { Dock = DockStyle.Fill, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder, Padding = new Padding(12, 0, 12, 12) };
        body.Controls.Add(_grd);
        body.Controls.Add(toolBar);

        Controls.Add(body);
        Controls.Add(header);

        Load += async (s, e) => await LoadDataAsync();
    }

    public async Task LoadDataAsync()
    {
        _staff = await _services.Auth.GetHousekeepingStaffAsync();
        _cmbStaff.Properties.DataSource = _staff;
        _cmbStaff.Properties.DisplayMember = "FullName";
        _cmbStaff.Properties.ValueMember = "Id";
        _cmbStaff.Properties.Columns.Clear();
        _cmbStaff.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo("FullName", "Personel"));

        var tasks = await _services.Housekeeping.GetTasksAsync(includeReady: !_chkOnlyPending.Checked);
        _lblStats.Text = $"Kirli: {tasks.Count(t => t.Status == HousekeepingStatus.Dirty)}  |  Temizleniyor: {tasks.Count(t => t.Status == HousekeepingStatus.Cleaning)}  |  Hazır: {tasks.Count(t => t.Status == HousekeepingStatus.Ready)}";

        _grd.DataSource = tasks;
        _vw.PopulateColumns();
        foreach (var f in new[] { "Id", "RoomId", "AssignedToUserId", "Status", "Priority", "RoomStatus" })
            if (_vw.Columns[f] != null) _vw.Columns[f].Visible = false;

        SetCol("RoomNumber", "Oda", 70);
        SetCol("Floor", "Kat", 55);
        SetCol("RoomTypeName", "Oda Tipi", 100);
        SetCol("RoomStatusDisplay", "Oda Durumu", 95);
        SetCol("StatusDisplay", "Temizlik Durumu", 125);
        SetCol("PriorityDisplay", "Öncelik", 85);
        SetCol("AssignedToName", "Atanan Personel", 145);
        SetCol("Notes", "Notlar", 260);
        SetCol("CreatedAt", "Oluşturulma", 120);
        SetCol("StartedAt", "Başlangıç", 120);
        SetCol("CompletedAt", "Tamamlanma", 120);

        foreach (var f in new[] { "CreatedAt", "StartedAt", "CompletedAt" })
            if (_vw.Columns[f] != null) UiHelper.SetDateFormat(_vw.Columns[f], true);
    }

    private async Task ChangeStatusAsync(HousekeepingStatus status)
    {
        if (_vw.GetFocusedRow() is not HousekeepingTaskDto dto) { UiHelper.ShowWarning("Lütfen listeden bir oda seçiniz."); return; }
        int? assignedId = dto.AssignedToUserId ?? (_cmbStaff.EditValue is int sid ? sid : null);
        var res = await _services.Housekeeping.AssignAndUpdateAsync(dto.Id, assignedId, status, dto.Priority, dto.Notes);
        if (!res.Success) UiHelper.ShowWarning(res.Message);
        else { UiHelper.ShowInfo(res.Message); await LoadDataAsync(); }
    }

    private async Task AssignSelectedAsync()
    {
        if (_vw.GetFocusedRow() is not HousekeepingTaskDto dto) { UiHelper.ShowWarning("Lütfen listeden bir görev seçiniz."); return; }
        if (_cmbStaff.EditValue is not int sid) { UiHelper.ShowWarning("Lütfen atanacak personeli seçiniz."); return; }
        var res = await _services.Housekeeping.AssignAndUpdateAsync(dto.Id, sid, dto.Status, dto.Priority, dto.Notes);
        if (!res.Success) UiHelper.ShowWarning(res.Message);
        else await LoadDataAsync();
    }

    private async Task CreateTaskDialogAsync()
    {
        var rooms = await _services.Rooms.GetRoomsAsync();
        using var frm = new XtraForm
        {
            Text = "Yeni Temizlik Görevi",
            ClientSize = new Size(380, 220),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false
        };
        var lc = new DevExpress.XtraLayout.LayoutControl { Dock = DockStyle.Fill };
        var cmbRoom = new LookUpEdit();
        cmbRoom.Properties.DataSource = rooms;
        cmbRoom.Properties.DisplayMember = "RoomNumber";
        cmbRoom.Properties.ValueMember = "Id";
        cmbRoom.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo("RoomNumber", "Oda"));
        cmbRoom.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo("StatusDisplay", "Durum"));
        var cmbSt = new ComboBoxEdit();
        foreach (TaskPriority p in Enum.GetValues(typeof(TaskPriority))) cmbSt.Properties.Items.Add(p.ToTurkish());
        cmbSt.SelectedIndex = 1;
        var txtNote = new TextEdit();
        var btn = new SimpleButton { Text = "Görev Oluştur", Height = 32 };
        btn.Click += async (s, e) =>
        {
            if (cmbRoom.EditValue is not int rid) { UiHelper.ShowWarning("Oda seçiniz."); return; }
            var r = await _services.Housekeeping.CreateTaskAsync(rid, _cmbStaff.EditValue as int?, (TaskPriority)(cmbSt.SelectedIndex + 1), txtNote.Text);
            if (!r.Success) UiHelper.ShowWarning(r.Message);
            else { frm.DialogResult = DialogResult.OK; frm.Close(); }
        };
        lc.Root.AddItem("Oda *", cmbRoom);
        lc.Root.AddItem("Öncelik", cmbSt);
        lc.Root.AddItem("Not", txtNote);
        lc.Root.AddItem("", btn).TextVisible = false;
        frm.Controls.Add(lc);
        if (frm.ShowDialog(this) == DialogResult.OK) await LoadDataAsync();
    }

    private void SetCol(string field, string caption, int width)
    {
        if (_vw.Columns[field] == null) return;
        _vw.Columns[field].Caption = caption;
        _vw.Columns[field].Width = width;
    }
}
