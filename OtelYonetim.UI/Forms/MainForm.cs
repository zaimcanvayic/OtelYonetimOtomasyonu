using System.Drawing;
using System.Drawing.Drawing2D;
using DevExpress.Utils;
using DevExpress.Utils.Svg;
using DevExpress.XtraBars.FluentDesignSystem;
using DevExpress.XtraEditors;
using OtelYonetim.Services;
using OtelYonetim.Services.Helpers;
using OtelYonetim.UI.Controls;
using OtelYonetim.UI.Helpers;

namespace OtelYonetim.UI.Forms;

public class MainForm : FluentDesignForm
{
    private readonly AppServices _services;
    private readonly Panel _menuContainer;
    private readonly FluentDesignFormContainer _contentContainer;
    private readonly Dictionary<string, XtraUserControl> _views = new();
    private readonly Dictionary<string, SidebarNavItem> _menuItems = new();
    private string _activeKey = "";
    private readonly LabelControl _lblHeaderTitle;
    private readonly LabelControl _lblUserBadge;
    private readonly LabelControl _lblClockBadge;
    private readonly System.Windows.Forms.Timer _clockTimer = new() { Interval = 1000 };

    public bool ShouldLogout { get; private set; }

    public MainForm(AppServices services)
    {
        _services = services;

        Text = "Grand Horizon Otel Yönetim Otomasyonu";
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1200, 720);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = UiTheme.PageBg;

        // 1. Temiz Beyaz SaaS Top Header (#FFFFFF + #E2E8F0 alt kenarlık)
        var topHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 60,
            BackColor = Color.White,
            Padding = new Padding(22, 0, 22, 0)
        };
        topHeader.Paint += (s, e) =>
        {
            using var p = new Pen(UiTheme.CardBorder, 1f);
            e.Graphics.DrawLine(p, 0, topHeader.Height - 1, topHeader.Width, topHeader.Height - 1);
        };

        _lblHeaderTitle = new LabelControl
        {
            Text = "Grand Horizon Otel Yönetim Paneli",
            Location = new Point(22, 19),
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            Appearance = { Font = new Font("Segoe UI Semibold", 11.5f, FontStyle.Bold), ForeColor = UiTheme.TextPrimary, TextOptions = { HotkeyPrefix = HKeyPrefix.Hide } }
        };

        var headerRight = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = new Padding(0, 12, 0, 0),
            BackColor = Color.White
        };

        var btnLogout = UiHelper.CreateToolbarButton("Çıkış", "logout", UiTheme.Rose, 88);
        btnLogout.Height = 34;
        btnLogout.Click += (s, e) =>
        {
            if (UiHelper.Confirm("Oturumu kapatıp giriş ekranına dönmek istiyor musunuz?", "Oturumu Kapat"))
            {
                ShouldLogout = true;
                Close();
            }
        };

        // Kullanıcı Profil Rozeti
        var userBadge = new SaaSCardPanel
        {
            Size = new Size(220, 34),
            CornerRadius = 17,
            CardBackColor = Color.FromArgb(239, 246, 255),
            BorderColor = Color.FromArgb(191, 219, 254),
            Padding = new Padding(12, 0, 12, 0),
            Margin = new Padding(8, 0, 0, 0)
        };
        var picUser = new PictureEdit
        {
            Dock = DockStyle.Left,
            Width = 18,
            Properties = { ShowMenu = false, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder, SizeMode = DevExpress.XtraEditors.Controls.PictureSizeMode.Squeeze },
            BackColor = Color.Transparent
        };
        picUser.SvgImage = SvgIconHelper.Get("guests", "#2563EB");
        _lblUserBadge = new LabelControl
        {
            Text = $" {AppSession.CurrentUser?.FullName} • {AppSession.CurrentUser?.RoleDisplay}",
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Appearance = { Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold), ForeColor = UiTheme.PrimaryDark, TextOptions = { VAlignment = VertAlignment.Center, HotkeyPrefix = HKeyPrefix.Hide } }
        };
        userBadge.Controls.Add(_lblUserBadge);
        userBadge.Controls.Add(picUser);

        // Tarih & Saat Rozeti
        var clockBadge = new SaaSCardPanel
        {
            Size = new Size(168, 34),
            CornerRadius = 17,
            CardBackColor = UiTheme.TableHeaderBg,
            BorderColor = UiTheme.CardBorder,
            Padding = new Padding(12, 0, 12, 0),
            Margin = new Padding(8, 0, 0, 0)
        };
        var picCal = new PictureEdit
        {
            Dock = DockStyle.Left,
            Width = 16,
            Properties = { ShowMenu = false, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder, SizeMode = DevExpress.XtraEditors.Controls.PictureSizeMode.Squeeze },
            BackColor = Color.Transparent
        };
        picCal.SvgImage = SvgIconHelper.Get("calendar", "#475569");
        _lblClockBadge = new LabelControl
        {
            Text = $" {DateTime.Now:dd.MM.yyyy HH:mm:ss}",
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Appearance = { Font = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold), ForeColor = Color.FromArgb(51, 65, 85), TextOptions = { VAlignment = VertAlignment.Center } }
        };
        clockBadge.Controls.Add(_lblClockBadge);
        clockBadge.Controls.Add(picCal);

        headerRight.Controls.Add(btnLogout);
        headerRight.Controls.Add(userBadge);
        headerRight.Controls.Add(clockBadge);

        topHeader.Controls.Add(headerRight);
        topHeader.Controls.Add(_lblHeaderTitle);

        // 2. Koyu ve Modern Sol Menü (#0F172A Sidebar — %100 güvenilir özel çizimli SaaS butonları)
        var sidebarHost = new Panel
        {
            Dock = DockStyle.Left,
            Width = 252,
            BackColor = UiTheme.SidebarBg
        };

        var brandBox = new Panel
        {
            Dock = DockStyle.Top,
            Height = 72,
            BackColor = UiTheme.SidebarBg,
            Padding = new Padding(16, 14, 16, 10)
        };
        brandBox.Paint += (s, e) =>
        {
            using var p = new Pen(Color.FromArgb(30, 41, 59), 1f);
            e.Graphics.DrawLine(p, 16, brandBox.Height - 1, brandBox.Width - 16, brandBox.Height - 1);
        };
        var logoBadge = new SaaSCardPanel
        {
            Bounds = new Rectangle(16, 17, 38, 38),
            CornerRadius = 10,
            CardBackColor = UiTheme.Primary,
            BorderColor = UiTheme.Indigo,
            Padding = new Padding(8)
        };
        var picLogo = new PictureEdit
        {
            Dock = DockStyle.Fill,
            Properties = { ShowMenu = false, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder, SizeMode = DevExpress.XtraEditors.Controls.PictureSizeMode.Squeeze },
            BackColor = Color.Transparent
        };
        picLogo.SvgImage = SvgIconHelper.Get("hotel", "#FFFFFF");
        logoBadge.Controls.Add(picLogo);

        var lblBrand = new LabelControl
        {
            Text = "GRAND HORIZON",
            Location = new Point(64, 19),
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            Appearance = { Font = new Font("Segoe UI Semibold", 11f, FontStyle.Bold), ForeColor = Color.White }
        };
        var lblBrandSub = new LabelControl
        {
            Text = "Otel Yönetim Paneli",
            Location = new Point(65, 39),
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            Appearance = { Font = new Font("Segoe UI", 8.25f), ForeColor = Color.FromArgb(148, 163, 184) }
        };
        brandBox.Controls.AddRange(new Control[] { logoBadge, lblBrand, lblBrandSub });

        _menuContainer = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.SidebarBg,
            AutoScroll = true,
            Padding = new Padding(0, 8, 0, 12)
        };

        BuildMenu();
        sidebarHost.Controls.Add(_menuContainer);
        sidebarHost.Controls.Add(brandBox);

        // 3. Ana İçerik Alanı (#F8FAFC soğuk açık gri)
        _contentContainer = new FluentDesignFormContainer
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.PageBg
        };

        var mainRight = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.PageBg };
        mainRight.Controls.Add(_contentContainer);
        mainRight.Controls.Add(topHeader);

        Controls.Add(mainRight);
        Controls.Add(sidebarHost);
        ControlContainer = _contentContainer;

        _clockTimer.Tick += (s, e) => _lblClockBadge.Text = $" {DateTime.Now:dd.MM.yyyy HH:mm:ss}";
        _clockTimer.Start();

        FormClosed += (s, e) => _clockTimer.Stop();
        Load += async (s, e) =>
        {
            var setting = await _services.Settings.GetSettingsAsync();
            Text = $"{setting.HotelName} — Otel Yönetim Otomasyonu";
            _lblHeaderTitle.Text = $"{setting.HotelName} • Yönetim Paneli";
            await NavigateAsync("dashboard");
        };
    }

    private void BuildMenu()
    {
        var itemsToAdd = new List<Control>();

        void AddSection(string groupTitle, (string Key, string Text, string Icon, string ColorHex)[] entries)
        {
            var allowed = entries.Where(x => AppSession.CanAccessModule(x.Key)).ToList();
            if (allowed.Count == 0) return;

            var lbl = new Label
            {
                Text = groupTitle,
                Height = 30,
                Width = 252,
                ForeColor = Color.FromArgb(100, 116, 139),
                BackColor = UiTheme.SidebarBg,
                Font = new Font("Segoe UI Semibold", 7.5f, FontStyle.Bold),
                Padding = new Padding(22, 12, 0, 0),
                TextAlign = ContentAlignment.BottomLeft
            };
            itemsToAdd.Add(lbl);

            foreach (var (key, text, icon, colorHex) in allowed)
            {
                var btn = new SidebarNavItem(key, text, SvgIconHelper.Get(icon, colorHex))
                {
                    Height = 42,
                    Width = 252
                };
                btn.Click += async (s, e) => await NavigateAsync(key);
                _menuItems[key] = btn;
                itemsToAdd.Add(btn);
            }
        }

        AddSection("GENEL", new[]
        {
            ("dashboard", "Dashboard", "dashboard", "#60A5FA")
        });

        AddSection("OTEL OPERASYONLARI", new[]
        {
            ("rooms", "Odalar & Durumlar", "rooms", "#2DD4BF"),
            ("guests", "Müşteriler", "guests", "#818CF8"),
            ("reservations", "Rezervasyonlar", "calendar", "#60A5FA"),
            ("frontdesk", "Check-in / Out", "frontdesk", "#34D399"),
            ("housekeeping", "Housekeeping", "housekeeping", "#FBBF24")
        });

        AddSection("FİNANS & RAPORLAR", new[]
        {
            ("folio", "Folio & Hizmetler", "folio", "#FBBF24"),
            ("payments", "Ödeme & Fatura", "payments", "#34D399"),
            ("reports", "Raporlar", "reports", "#A78BFA")
        });

        AddSection("YÖNETİM", new[]
        {
            ("settings", "Ayarlar & Yedek", "settings", "#94A3B8")
        });

        // WinForms DockStyle.Top ters sırada eklenince yukarıdan aşağı doğru düzgün dizilir
        for (int i = itemsToAdd.Count - 1; i >= 0; i--)
        {
            var c = itemsToAdd[i];
            c.Dock = DockStyle.Top;
            _menuContainer.Controls.Add(c);
        }
    }

    public async Task NavigateAsync(string key)
    {
        if (!AppSession.CanAccessModule(key)) return;

        if (!_views.TryGetValue(key, out var control))
        {
            control = key switch
            {
                "dashboard" => new DashboardControl(_services),
                "rooms" => new RoomsControl(_services),
                "guests" => new GuestsControl(_services),
                "reservations" => new ReservationsControl(_services),
                "frontdesk" => new FrontDeskControl(_services),
                "folio" => new FolioControl(_services),
                "payments" => new PaymentsControl(_services),
                "housekeeping" => new HousekeepingControl(_services),
                "reports" => new ReportsControl(_services),
                "settings" => new SettingsControl(_services),
                _ => new DashboardControl(_services)
            };
            control.Dock = DockStyle.Fill;
            _views[key] = control;
        }
        else if (_activeKey != key)
        {
            await RefreshViewAsync(control);
        }

        _contentContainer.SuspendLayout();
        _contentContainer.Controls.Clear();
        _contentContainer.Controls.Add(control);
        _contentContainer.ResumeLayout();

        _activeKey = key;
        foreach (var kv in _menuItems)
            kv.Value.IsActive = kv.Key == key;
    }

    private static async Task RefreshViewAsync(XtraUserControl control)
    {
        try
        {
            switch (control)
            {
                case DashboardControl c: await c.LoadDataAsync(); break;
                case RoomsControl c: await c.LoadDataAsync(); break;
                case GuestsControl c: await c.LoadDataAsync(); break;
                case ReservationsControl c: await c.LoadDataAsync(); break;
                case FrontDeskControl c: await c.LoadDataAsync(); break;
                case FolioControl c: await c.LoadDataAsync(); break;
                case PaymentsControl c: await c.LoadDataAsync(); break;
                case HousekeepingControl c: await c.LoadDataAsync(); break;
                case ReportsControl c: await c.LoadDataAsync(); break;
                case SettingsControl c: await c.LoadDataAsync(); break;
            }
        }
        catch (Exception ex)
        {
            FileLogger.Error("Ekran yenileme hatası", ex);
        }
    }
}

public class SidebarNavItem : Control
{
    private bool _isActive;
    private bool _isHovered;
    private readonly Image _iconBitmap;

    public string Key { get; }
    public bool IsActive
    {
        get => _isActive;
        set { if (_isActive != value) { _isActive = value; Invalidate(); } }
    }

    public SidebarNavItem(string key, string text, SvgImage svg)
    {
        Key = key;
        Text = text;
        _iconBitmap = new SvgBitmap(svg).Render(new Size(18, 18), null);
        Cursor = Cursors.Hand;
        DoubleBuffered = true;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _isHovered = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _isHovered = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        using (var bg = new SolidBrush(UiTheme.SidebarBg))
            g.FillRectangle(bg, ClientRectangle);

        var pillRect = new Rectangle(10, 3, Width - 20, Height - 6);
        if (_isActive || _isHovered)
        {
            var fill = _isActive ? Color.FromArgb(30, 58, 138) : UiTheme.SidebarHover;
            using var path = SaaSCardPanel.CreateRoundRect(pillRect, 8);
            using var fillBrush = new SolidBrush(fill);
            g.FillPath(fillBrush, path);

            if (_isActive)
            {
                using var borderPen = new Pen(Color.FromArgb(80, 96, 165, 250), 1f);
                g.DrawPath(borderPen, path);

                var accentRect = new Rectangle(10, 9, 4, Height - 18);
                using var accentBrush = new LinearGradientBrush(accentRect, UiTheme.Primary, UiTheme.Indigo, LinearGradientMode.Vertical);
                g.FillRectangle(accentBrush, accentRect);
            }
        }

        // İkon
        int iconY = (Height - 18) / 2;
        g.DrawImage(_iconBitmap, new Rectangle(24, iconY, 18, 18));

        // Metin
        var textRect = new Rectangle(52, 0, Width - 64, Height);
        var fg = _isActive || _isHovered ? Color.White : Color.FromArgb(226, 232, 240);
        using var font = _isActive
            ? new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold)
            : new Font("Segoe UI", 9.5f, FontStyle.Regular);

        TextRenderer.DrawText(g, Text, font, textRect, fg,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _iconBitmap?.Dispose();
        base.Dispose(disposing);
    }
}
