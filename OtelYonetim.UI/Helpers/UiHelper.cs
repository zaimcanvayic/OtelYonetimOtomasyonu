using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text;
using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraSplashScreen;
using OtelYonetim.Entities.Enums;
using OtelYonetim.Services.Helpers;

namespace OtelYonetim.UI.Helpers;

public static class UiTheme
{
    // Durum Renkleri
    public static readonly Color Available = Color.FromArgb(16, 185, 129);    // Zümrüt Yeşili (#10B981)
    public static readonly Color Occupied = Color.FromArgb(239, 68, 68);      // Kırmızı/Rose (#EF4444)
    public static readonly Color Dirty = Color.FromArgb(245, 158, 11);        // Turuncu/Amber (#F59E0B)
    public static readonly Color Maintenance = Color.FromArgb(100, 116, 139); // Slate Gri (#64748B)

    // SaaS Kurumsal Palet
    public static readonly Color SidebarBg = Color.FromArgb(15, 23, 42);      // #0F172A
    public static readonly Color SidebarHover = Color.FromArgb(30, 41, 59);   // #1E293B
    public static readonly Color SidebarText = Color.FromArgb(203, 213, 225); // #CBD5E1
    public static readonly Color PageBg = Color.FromArgb(248, 250, 252);      // #F8FAFC
    public static readonly Color CardBg = Color.White;                        // #FFFFFF
    public static readonly Color CardBorder = Color.FromArgb(226, 232, 240);  // #E2E8F0
    public static readonly Color TableHeaderBg = Color.FromArgb(241, 245, 249); // #F1F5F9
    public static readonly Color TableHoverBg = Color.FromArgb(239, 246, 255);  // #EFF6FF
    public static readonly Color TextPrimary = Color.FromArgb(15, 23, 42);    // #0F172A
    public static readonly Color TextSecondary = Color.FromArgb(100, 116, 139); // #64748B

    public static readonly Color Primary = Color.FromArgb(59, 130, 246);      // #3B82F6
    public static readonly Color PrimaryDark = Color.FromArgb(37, 99, 235);   // #2563EB
    public static readonly Color Indigo = Color.FromArgb(99, 102, 241);       // #6366F1
    public static readonly Color Purple = Color.FromArgb(124, 58, 237);       // #7C3AED
    public static readonly Color Teal = Color.FromArgb(13, 148, 136);         // #0D9488
    public static readonly Color Amber = Color.FromArgb(245, 158, 11);        // #F59E0B
    public static readonly Color Emerald = Color.FromArgb(16, 185, 129);      // #10B981
    public static readonly Color Rose = Color.FromArgb(239, 68, 68);          // #EF4444

    public static Color ForRoomStatus(RoomStatus status) => status switch
    {
        RoomStatus.Available => Available,
        RoomStatus.Occupied => Occupied,
        RoomStatus.Dirty => Dirty,
        RoomStatus.Maintenance => Maintenance,
        _ => Maintenance
    };

    public static Color ForHousekeepingStatus(HousekeepingStatus status) => status switch
    {
        HousekeepingStatus.Dirty => Dirty,
        HousekeepingStatus.Cleaning => Primary,
        HousekeepingStatus.Ready => Available,
        _ => Maintenance
    };

    public static Color ForReservationStatus(ReservationStatus status) => status switch
    {
        ReservationStatus.Pending => Amber,
        ReservationStatus.Confirmed => Primary,
        ReservationStatus.CheckedIn => Available,
        ReservationStatus.CheckedOut => Maintenance,
        ReservationStatus.Cancelled => Occupied,
        ReservationStatus.NoShow => Purple,
        _ => Maintenance
    };

    public static bool IsDarkTheme()
    {
        var palette = UserLookAndFeel.Default.ActiveSvgPaletteName ?? "";
        var skin = UserLookAndFeel.Default.ActiveSkinName ?? "";
        return palette.Contains("Dark", StringComparison.OrdinalIgnoreCase)
            || skin.Contains("Dark", StringComparison.OrdinalIgnoreCase)
            || skin.Contains("Black", StringComparison.OrdinalIgnoreCase)
            || skin.Contains("Sharp", StringComparison.OrdinalIgnoreCase);
    }

    public static Font HeadingFont(float size = 14f) => new("Segoe UI Semibold", size, FontStyle.Bold);
    public static Font SubHeadingFont(float size = 10f) => new("Segoe UI Semibold", size, FontStyle.Bold);
    public static Font BodyFont(float size = 9.5f) => new("Segoe UI", size, FontStyle.Regular);
    public static Font BigNumberFont(float size = 22f) => new("Segoe UI Semibold", size, FontStyle.Bold);
}

public class SaaSCardPanel : Panel
{
    public int CornerRadius { get; set; } = 12;
    public Color BorderColor { get; set; } = UiTheme.CardBorder;
    public Color CardBackColor { get; set; } = UiTheme.CardBg;
    public Color? TopAccentColor { get; set; }

    public SaaSCardPanel()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Padding = new Padding(14);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var shadowRect = new Rectangle(2, 3, Width - 5, Height - 5);
        var cardRect = new Rectangle(1, 1, Width - 4, Height - 4);
        if (cardRect.Width <= 4 || cardRect.Height <= 4) return;

        using (var shadowPath = CreateRoundRect(shadowRect, CornerRadius))
        using (var shadowBrush = new SolidBrush(Color.FromArgb(14, 15, 23, 42)))
        {
            g.FillPath(shadowBrush, shadowPath);
        }

        using var cardPath = CreateRoundRect(cardRect, CornerRadius);
        using var bgBrush = new SolidBrush(CardBackColor);
        using var borderPen = new Pen(BorderColor, 1f);
        g.FillPath(bgBrush, cardPath);

        if (TopAccentColor.HasValue)
        {
            var oldClip = g.Clip;
            g.SetClip(cardPath);
            using var accentBrush = new SolidBrush(TopAccentColor.Value);
            g.FillRectangle(accentBrush, cardRect.X, cardRect.Y, cardRect.Width, 4);
            g.Clip = oldClip;
        }

        g.DrawPath(borderPen, cardPath);
    }

    public static GraphicsPath CreateRoundRect(Rectangle r, int radius)
    {
        var path = new GraphicsPath();
        int d = Math.Max(2, radius * 2);
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}

public static class SvgIconHelper
{
    private static readonly Dictionary<string, SvgImage> Cache = new();

    public static SvgImage Get(string name, string colorHex = "#334155")
    {
        var key = $"{name}_{colorHex}";
        if (Cache.TryGetValue(key, out var cached)) return cached;

        var path = name switch
        {
            "dashboard" => "<rect x='3' y='3' width='7' height='7' rx='1'/><rect x='14' y='3' width='7' height='7' rx='1'/><rect x='14' y='14' width='7' height='7' rx='1'/><rect x='3' y='14' width='7' height='7' rx='1'/>",
            "rooms" => "<path d='M3 7v11M3 14h18M21 18v-7a2 2 0 0 0-2-2h-7v5M7 11a1.5 1.5 0 1 0 0-3 1.5 1.5 0 0 0 0 3z'/>",
            "guests" => "<path d='M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2'/><circle cx='9' cy='7' r='4'/><path d='M22 21v-2a4 4 0 0 0-3-3.87'/><path d='M16 3.13a4 4 0 0 1 0 7.75'/>",
            "calendar" => "<rect x='3' y='4' width='18' height='18' rx='2'/><line x1='16' y1='2' x2='16' y2='6'/><line x1='8' y1='2' x2='8' y2='6'/><line x1='3' y1='10' x2='21' y2='10'/>",
            "frontdesk" => "<path d='M15 3h4a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2h-4'/><polyline points='10 17 15 12 10 7'/><line x1='15' y1='12' x2='3' y2='12'/>",
            "folio" => "<path d='M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z'/><polyline points='14 2 14 8 20 8'/><line x1='8' y1='13' x2='16' y2='13'/><line x1='8' y1='17' x2='16' y2='17'/>",
            "payments" => "<rect x='2' y='5' width='20' height='14' rx='2'/><line x1='2' y1='10' x2='22' y2='10'/>",
            "housekeeping" => "<path d='M12 3l1.9 5.8h6.1l-4.9 3.6 1.9 5.8-5-3.6-5 3.6 1.9-5.8-4.9-3.6h6.1z'/>",
            "reports" => "<line x1='18' y1='20' x2='18' y2='10'/><line x1='12' y1='20' x2='12' y2='4'/><line x1='6' y1='20' x2='6' y2='14'/>",
            "settings" => "<circle cx='12' cy='12' r='3'/><path d='M19.4 15a1.65 1.65 0 0 0 .33 1.82l.06.06a2 2 0 1 1-2.83 2.83l-.06-.06a1.65 1.65 0 0 0-1.82-.33 1.65 1.65 0 0 0-1 1.51V21a2 2 0 1 1-4 0v-.09a1.65 1.65 0 0 0-1-1.51 1.65 1.65 0 0 0-1.82.33l-.06.06a2 2 0 1 1-2.83-2.83l.06-.06a1.65 1.65 0 0 0 .33-1.82 1.65 1.65 0 0 0-1.51-1H3a2 2 0 1 1 0-4h.09a1.65 1.65 0 0 0 1.51-1 1.65 1.65 0 0 0-.33-1.82l-.06-.06a2 2 0 1 1 2.83-2.83l.06.06a1.65 1.65 0 0 0 1.82.33H9a1.65 1.65 0 0 0 1-1.51V3a2 2 0 1 1 4 0v.09a1.65 1.65 0 0 0 1 1.51 1.65 1.65 0 0 0 1.82-.33l.06-.06a2 2 0 1 1 2.83 2.83l-.06.06a1.65 1.65 0 0 0-.33 1.82V9c.26.6.77 1.02 1.51 1H21a2 2 0 1 1 0 4h-.09a1.65 1.65 0 0 0-1.51 1z'/>",
            "add" => "<line x1='12' y1='5' x2='12' y2='19'/><line x1='5' y1='12' x2='19' y2='12'/>",
            "edit" => "<path d='M11 4H4a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2v-7'/><path d='M18.5 2.5a2.12 2.12 0 0 1 3 3L12 15l-4 1 1-4z'/>",
            "delete" => "<polyline points='3 6 5 6 21 6'/><path d='M19 6l-1 14a2 2 0 0 1-2 2H8a2 2 0 0 1-2-2L5 6'/><path d='M10 11v6M14 11v6M9 6V4h6v2'/>",
            "refresh" => "<polyline points='23 4 23 10 17 10'/><path d='M20.49 15a9 9 0 1 1-2.12-9.36L23 10'/>",
            "excel" => "<path d='M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z'/><polyline points='14 2 14 8 20 8'/><line x1='9' y1='13' x2='15' y2='19'/><line x1='15' y1='13' x2='9' y2='19'/>",
            "pdf" => "<path d='M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z'/><polyline points='14 2 14 8 20 8'/><path d='M9 15h6'/>",
            "print" => "<polyline points='6 9 6 2 18 2 18 9'/><path d='M6 18H4a2 2 0 0 1-2-2v-5a2 2 0 0 1 2-2h16a2 2 0 0 1 2 2v5a2 2 0 0 1-2 2h-2'/><rect x='6' y='14' width='12' height='8'/>",
            "check" => "<polyline points='20 6 9 17 4 12'/>",
            "cancel" => "<circle cx='12' cy='12' r='10'/><line x1='15' y1='9' x2='9' y2='15'/><line x1='9' y1='9' x2='15' y2='15'/>",
            "hotel" => "<path d='M3 21h18M5 21V7l7-4 7 4v14M9 11h1M14 11h1M9 15h1M14 15h1'/>",
            "logout" => "<path d='M9 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h4'/><polyline points='16 17 21 12 16 7'/><line x1='21' y1='12' x2='9' y2='12'/>",
            "search" => "<circle cx='11' cy='11' r='8'/><line x1='21' y1='21' x2='16.65' y2='16.65'/>",
            "swap" => "<polyline points='17 1 21 5 17 9'/><path d='M3 11V9a4 4 0 0 1 4-4h14'/><polyline points='7 23 3 19 7 15'/><path d='M21 13v2a4 4 0 0 1-4 4H3'/>",
            "backup" => "<path d='M19 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h11l5 5v11a2 2 0 0 1-2 2z'/><polyline points='17 21 17 13 7 13 7 21'/><polyline points='7 3 7 8 15 8'/>",
            "star" => "<polygon points='12 2 15.09 8.26 22 9.27 17 14.14 18.18 21.02 12 17.77 5.82 21.02 7 14.14 2 9.27 8.91 8.26 12 2'/>",
            _ => "<circle cx='12' cy='12' r='9'/>"
        };

        var svgXml = $"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' width='24' height='24' fill='none' stroke='{colorHex}' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'>{path}</svg>";
        using var ms = new MemoryStream(Encoding.UTF8.GetBytes(svgXml));
        var img = SvgImage.FromStream(ms);
        Cache[key] = img;
        return img;
    }
}

public static class UiHelper
{
    public static void ShowInfo(string message, string title = "Bilgi") =>
        XtraMessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Information);

    public static void ShowWarning(string message, string title = "Uyarı") =>
        XtraMessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Warning);

    public static void ShowError(string message, string title = "Hata") =>
        XtraMessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Error);

    public static bool Confirm(string message, string title = "Onay") =>
        XtraMessageBox.Show(message, title, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

    public static async Task RunWithWaitAsync(Control owner, Func<Task> action, string description = "İşlem yapılıyor...")
    {
        try
        {
            var form = owner.FindForm();
            SplashScreenManager.ShowForm(form, typeof(Forms.AppWaitForm), true, true, false);
            SplashScreenManager.Default?.SetWaitFormDescription(description);
            await action();
        }
        catch (Exception ex)
        {
            FileLogger.Error($"UI İşlem hatası: {description}", ex);
            ShowError($"Beklenmeyen bir hata oluştu:\n{ex.Message}");
        }
        finally
        {
            if (SplashScreenManager.Default != null && SplashScreenManager.Default.IsSplashFormVisible)
                SplashScreenManager.CloseForm(false);
        }
    }

    public static void ConfigureStandardGrid(GridControl grid, GridView view, string exportName = "Rapor")
    {
        view.OptionsBehavior.Editable = false;
        view.OptionsBehavior.ReadOnly = true;
        view.OptionsView.ShowGroupPanel = true;
        view.OptionsView.ShowAutoFilterRow = true;
        view.OptionsView.ShowFooter = true;
        view.OptionsView.EnableAppearanceEvenRow = true;
        view.OptionsView.ColumnAutoWidth = true;
        view.OptionsView.RowAutoHeight = false;
        view.OptionsView.ShowVerticalLines = DefaultBoolean.False;
        view.OptionsView.ShowHorizontalLines = DefaultBoolean.True;
        view.RowHeight = 36;
        view.ColumnPanelRowHeight = 38;
        view.OptionsSelection.EnableAppearanceFocusedCell = false;
        view.OptionsSelection.EnableAppearanceFocusedRow = true;
        view.OptionsFind.AlwaysVisible = false;
        view.GroupPanelText = "Gruplamak için bir sütun başlığını buraya sürükleyin";
        view.OptionsMenu.EnableColumnMenu = true;
        view.OptionsMenu.EnableFooterMenu = true;
        view.OptionsMenu.EnableGroupPanelMenu = true;
        view.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;

        // Modern SaaS Tablo Stilleri
        view.Appearance.HeaderPanel.BackColor = UiTheme.TableHeaderBg;
        view.Appearance.HeaderPanel.ForeColor = UiTheme.TextPrimary;
        view.Appearance.HeaderPanel.Font = new Font("Segoe UI Semibold", 9f, FontStyle.Bold);
        view.Appearance.HeaderPanel.Options.UseBackColor = true;
        view.Appearance.HeaderPanel.Options.UseForeColor = true;
        view.Appearance.HeaderPanel.Options.UseFont = true;

        view.Appearance.Row.Font = new Font("Segoe UI", 9.25f);
        view.Appearance.Row.ForeColor = UiTheme.TextPrimary;
        view.Appearance.Row.BackColor = Color.White;
        view.Appearance.Row.Options.UseFont = true;
        view.Appearance.Row.Options.UseForeColor = true;
        view.Appearance.Row.Options.UseBackColor = true;

        view.Appearance.EvenRow.BackColor = Color.FromArgb(248, 250, 252);
        view.Appearance.EvenRow.Options.UseBackColor = true;

        view.Appearance.FocusedRow.BackColor = UiTheme.TableHoverBg;
        view.Appearance.FocusedRow.ForeColor = UiTheme.TextPrimary;
        view.Appearance.FocusedRow.Options.UseBackColor = true;
        view.Appearance.FocusedRow.Options.UseForeColor = true;

        view.Appearance.HorzLine.BackColor = UiTheme.CardBorder;
        view.Appearance.HorzLine.Options.UseBackColor = true;

        // Satır üzerine gelince yumuşak mavi vurgulama (Hover)
        int hoveredRow = GridControl.InvalidRowHandle;
        view.MouseMove += (s, e) =>
        {
            var hit = view.CalcHitInfo(e.Location);
            int newHover = hit.InRow ? hit.RowHandle : GridControl.InvalidRowHandle;
            if (newHover != hoveredRow)
            {
                int old = hoveredRow;
                hoveredRow = newHover;
                if (old != GridControl.InvalidRowHandle) view.RefreshRow(old);
                if (hoveredRow != GridControl.InvalidRowHandle) view.RefreshRow(hoveredRow);
            }
        };
        view.MouseLeave += (s, e) =>
        {
            if (hoveredRow != GridControl.InvalidRowHandle)
            {
                int old = hoveredRow;
                hoveredRow = GridControl.InvalidRowHandle;
                view.RefreshRow(old);
            }
        };
        view.RowStyle += (s, e) =>
        {
            if (e.RowHandle == hoveredRow && e.RowHandle != view.FocusedRowHandle)
            {
                e.Appearance.BackColor = UiTheme.TableHoverBg;
                e.HighPriority = true;
            }
        };

        // Sağ tık menüsüne Excel ve PDF dışa aktarma ekle
        view.PopupMenuShowing += (s, e) =>
        {
            if (e.MenuType is GridMenuType.Row or GridMenuType.User or GridMenuType.Summary)
            {
                var excelItem = new DevExpress.Utils.Menu.DXMenuItem("Excel'e Aktar (.xlsx)", (sender, args) =>
                    ExportGridToExcel(grid, exportName));
                excelItem.ImageOptions.SvgImage = SvgIconHelper.Get("excel", "#10B981");
                e.Menu.Items.Add(excelItem);

                var pdfItem = new DevExpress.Utils.Menu.DXMenuItem("PDF'e Aktar (.pdf)", (sender, args) =>
                    ExportGridToPdf(grid, exportName));
                pdfItem.ImageOptions.SvgImage = SvgIconHelper.Get("pdf", "#EF4444");
                e.Menu.Items.Add(pdfItem);
            }
        };
    }

    public static void DrawPillBadge(RowCellCustomDrawEventArgs e, string text, Color bgColor, Color textColor, bool drawBorder = false)
    {
        e.DefaultDraw();
        using (var clearBrush = new SolidBrush(e.Appearance.BackColor))
            e.Cache.FillRectangle(clearBrush, e.Bounds);

        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var font = new Font("Segoe UI Semibold", 8.25f, FontStyle.Bold);
        var textSize = TextRenderer.MeasureText(text, font);
        int pillW = Math.Min(e.Bounds.Width - 10, Math.Max(68, textSize.Width + 16));
        int pillH = 24;
        var rect = new Rectangle(
            e.Bounds.X + 6,
            e.Bounds.Y + (e.Bounds.Height - pillH) / 2,
            pillW,
            pillH);

        using var path = SaaSCardPanel.CreateRoundRect(rect, 11);
        using var bg = new SolidBrush(bgColor);
        e.Graphics.FillPath(bg, path);

        if (drawBorder)
        {
            using var pen = new Pen(Color.FromArgb(80, textColor), 1f);
            e.Graphics.DrawPath(pen, path);
        }

        TextRenderer.DrawText(e.Graphics, text, font, rect, textColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        e.Handled = true;
    }

    public static void AttachStatusBadge(GridView view, string columnName, Func<string, (Color Bg, Color Fg)> colorSelector)
    {
        view.CustomDrawCell += (s, e) =>
        {
            if (e.Column.FieldName != columnName || e.RowHandle < 0) return;
            var txt = e.DisplayText ?? "";
            if (string.IsNullOrWhiteSpace(txt)) return;
            var (bg, fg) = colorSelector(txt);
            DrawPillBadge(e, txt, bg, fg);
        };
    }

    public static (Color Bg, Color Fg) GetStatusBadgeColors(string statusText)
    {
        var s = statusText.ToLowerInvariant();
        if (s.Contains("giriş") || s.Contains("boş") || s.Contains("hazır") || s.Contains("aktif"))
            return (Color.FromArgb(209, 250, 229), Color.FromArgb(4, 120, 87));     // Zümrüt
        if (s.Contains("onay") || s.Contains("temizleniyor"))
            return (Color.FromArgb(219, 234, 254), Color.FromArgb(29, 78, 216));    // Mavi
        if (s.Contains("bekliyor") || s.Contains("kirli"))
            return (Color.FromArgb(254, 243, 199), Color.FromArgb(180, 83, 9));     // Amber
        if (s.Contains("iptal") || s.Contains("dolu"))
            return (Color.FromArgb(254, 226, 226), Color.FromArgb(185, 28, 28));    // Rose
        if (s.Contains("no-show"))
            return (Color.FromArgb(237, 233, 254), Color.FromArgb(109, 40, 217));   // Mor
        return (Color.FromArgb(241, 245, 249), Color.FromArgb(71, 85, 105));        // Çıkış Yapıldı / Bakımda (Slate)
    }

    public static void ExportGridToExcel(GridControl grid, string defaultFileName)
    {
        using var sfd = new SaveFileDialog
        {
            Filter = "Excel Dosyası (*.xlsx)|*.xlsx",
            FileName = $"{defaultFileName}_{DateTime.Now:yyyyMMdd_HHmm}.xlsx"
        };
        if (sfd.ShowDialog() == DialogResult.OK)
        {
            try
            {
                grid.ExportToXlsx(sfd.FileName);
                ShowInfo($"Dosya başarıyla dışa aktarıldı:\n{sfd.FileName}", "Excel Aktarım");
            }
            catch (Exception ex)
            {
                FileLogger.Error("Excel export hatası", ex);
                ShowError($"Excel aktarımı başarısız: {ex.Message}");
            }
        }
    }

    public static void ExportGridToPdf(GridControl grid, string defaultFileName)
    {
        using var sfd = new SaveFileDialog
        {
            Filter = "PDF Dosyası (*.pdf)|*.pdf",
            FileName = $"{defaultFileName}_{DateTime.Now:yyyyMMdd_HHmm}.pdf"
        };
        if (sfd.ShowDialog() == DialogResult.OK)
        {
            try
            {
                grid.ExportToPdf(sfd.FileName);
                ShowInfo($"PDF dosyası başarıyla oluşturuldu:\n{sfd.FileName}", "PDF Aktarım");
            }
            catch (Exception ex)
            {
                FileLogger.Error("PDF export hatası", ex);
                ShowError($"PDF aktarımı başarısız: {ex.Message}");
            }
        }
    }

    public static SimpleButton CreateToolbarButton(string text, string svgName, Color accentColor, int width = 120)
    {
        var btn = new SimpleButton
        {
            Text = text,
            Size = new Size(width, 36),
            AllowFocus = false,
            Margin = new Padding(6, 0, 0, 0)
        };
        btn.LookAndFeel.UseDefaultLookAndFeel = false;
        btn.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        btn.Appearance.Font = new Font("Segoe UI Semibold", 9f, FontStyle.Bold);
        btn.Appearance.Options.UseBackColor = true;
        btn.Appearance.Options.UseForeColor = true;
        btn.Appearance.Options.UseBorderColor = true;
        btn.Appearance.Options.UseFont = true;
        btn.ImageOptions.SvgImageSize = new Size(15, 15);
        btn.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;

        // Buton türüne göre kurumsal SaaS renk stili
        if (svgName == "add" || svgName == "check" || svgName == "frontdesk")
        {
            // Dolgulu canlı birincil / zümrüt buton
            var fill = svgName == "add" ? UiTheme.Primary : accentColor;
            btn.Appearance.BackColor = fill;
            btn.Appearance.ForeColor = Color.White;
            btn.Appearance.BorderColor = fill;
            btn.AppearanceHovered.BackColor = ControlPaint.Dark(fill, 0.08f);
            btn.AppearanceHovered.ForeColor = Color.White;
            btn.ImageOptions.SvgImage = SvgIconHelper.Get(svgName, "#FFFFFF");
        }
        else if (svgName == "excel")
        {
            // Koyu yeşil (#10B981) dolgulu buton
            btn.Appearance.BackColor = UiTheme.Emerald;
            btn.Appearance.ForeColor = Color.White;
            btn.Appearance.BorderColor = UiTheme.Emerald;
            btn.AppearanceHovered.BackColor = Color.FromArgb(5, 150, 105);
            btn.ImageOptions.SvgImage = SvgIconHelper.Get(svgName, "#FFFFFF");
        }
        else if (svgName == "delete" || svgName == "cancel" || svgName == "logout")
        {
            // Yumuşak Rose (#EF4444)
            btn.Appearance.BackColor = Color.FromArgb(254, 242, 242);
            btn.Appearance.ForeColor = UiTheme.Rose;
            btn.Appearance.BorderColor = Color.FromArgb(254, 202, 202);
            btn.AppearanceHovered.BackColor = UiTheme.Rose;
            btn.AppearanceHovered.ForeColor = Color.White;
            btn.ImageOptions.SvgImage = SvgIconHelper.Get(svgName, "#EF4444");
        }
        else if (svgName == "edit" || svgName == "swap")
        {
            // Yumuşak Amber / Turuncu
            btn.Appearance.BackColor = Color.FromArgb(255, 251, 235);
            btn.Appearance.ForeColor = Color.FromArgb(180, 83, 9);
            btn.Appearance.BorderColor = Color.FromArgb(253, 230, 138);
            btn.AppearanceHovered.BackColor = Color.FromArgb(254, 243, 199);
            btn.ImageOptions.SvgImage = SvgIconHelper.Get(svgName, "#D97706");
        }
        else if (svgName == "pdf" || svgName == "print")
        {
            btn.Appearance.BackColor = Color.FromArgb(238, 242, 255);
            btn.Appearance.ForeColor = UiTheme.Indigo;
            btn.Appearance.BorderColor = Color.FromArgb(199, 210, 254);
            btn.AppearanceHovered.BackColor = Color.FromArgb(224, 231, 255);
            btn.ImageOptions.SvgImage = SvgIconHelper.Get(svgName, "#4F46E5");
        }
        else
        {
            // Nötr Slate (Yenile vb.)
            btn.Appearance.BackColor = UiTheme.TableHeaderBg;
            btn.Appearance.ForeColor = Color.FromArgb(51, 65, 85);
            btn.Appearance.BorderColor = UiTheme.CardBorder;
            btn.AppearanceHovered.BackColor = Color.FromArgb(226, 232, 240);
            btn.ImageOptions.SvgImage = SvgIconHelper.Get(svgName, "#475569");
        }

        return btn;
    }

    public static PanelControl CreateModuleHeader(string title, string subtitle, string svgName, Color accentColor, out FlowLayoutPanel rightActions)
    {
        var panel = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 76,
            BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder,
            Padding = new Padding(18, 12, 18, 12)
        };
        panel.Appearance.BackColor = UiTheme.PageBg;
        panel.Appearance.Options.UseBackColor = true;

        var card = new SaaSCardPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14, 8, 14, 8),
            CornerRadius = 10
        };

        var left = new Panel
        {
            Dock = DockStyle.Left,
            Width = 460,
            BackColor = Color.Transparent
        };

        var iconBadge = new SaaSCardPanel
        {
            Bounds = new Rectangle(0, 2, 38, 38),
            CornerRadius = 9,
            CardBackColor = Color.FromArgb(24, accentColor),
            BorderColor = Color.FromArgb(50, accentColor),
            Padding = new Padding(7)
        };
        var pic = new PictureEdit
        {
            Dock = DockStyle.Fill,
            Properties = { ShowMenu = false, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder, SizeMode = DevExpress.XtraEditors.Controls.PictureSizeMode.Squeeze },
            BackColor = Color.Transparent
        };
        pic.SvgImage = SvgIconHelper.Get(svgName, ColorTranslator.ToHtml(accentColor));
        iconBadge.Controls.Add(pic);

        var lblTitle = new LabelControl
        {
            Text = title,
            Location = new Point(48, 0),
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            Appearance = { Font = new Font("Segoe UI Semibold", 13.5f, FontStyle.Bold), ForeColor = UiTheme.TextPrimary, TextOptions = { HotkeyPrefix = HKeyPrefix.Hide } }
        };
        var lblSub = new LabelControl
        {
            Text = subtitle,
            Location = new Point(49, 24),
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            Appearance = { Font = UiTheme.BodyFont(8.5f), ForeColor = UiTheme.TextSecondary, TextOptions = { HotkeyPrefix = HKeyPrefix.Hide } }
        };

        left.Controls.AddRange(new Control[] { iconBadge, lblTitle, lblSub });

        rightActions = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = new Padding(0, 2, 0, 0),
            BackColor = Color.Transparent
        };

        card.Controls.Add(rightActions);
        card.Controls.Add(left);
        panel.Controls.Add(card);
        return panel;
    }

    public static void SetCurrencyFormat(DevExpress.XtraGrid.Columns.GridColumn col, bool bold = true)
    {
        col.DisplayFormat.FormatType = FormatType.Numeric;
        col.DisplayFormat.FormatString = "#,##0.00 '₺'";
        if (bold)
        {
            col.AppearanceCell.Font = new Font("Segoe UI Semibold", 9.25f, FontStyle.Bold);
            col.AppearanceCell.Options.UseFont = true;
        }
    }

    public static void SetDateFormat(DevExpress.XtraGrid.Columns.GridColumn col, bool includeTime = false)
    {
        col.DisplayFormat.FormatType = FormatType.DateTime;
        col.DisplayFormat.FormatString = includeTime ? "dd.MM.yyyy HH:mm" : "dd.MM.yyyy";
    }
}
