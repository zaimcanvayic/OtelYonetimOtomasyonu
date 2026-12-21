using System.Drawing;
using DevExpress.XtraEditors;
using DevExpress.XtraLayout;
using OtelYonetim.Services;
using OtelYonetim.UI.Helpers;

namespace OtelYonetim.UI.Forms;

public class LoginForm : XtraForm
{
    private readonly AppServices _services;
    private readonly TextEdit _txtUsername;
    private readonly TextEdit _txtPassword;
    private readonly CheckEdit _chkShowPassword;
    private readonly SimpleButton _btnLogin;
    private readonly LabelControl _lblError;

    public LoginForm(AppServices services)
    {
        _services = services;

        Text = "Giriş Yap — Grand Horizon Otel Otomasyonu";
        ClientSize = new Size(760, 440);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = true;
        Shown += (s, e) => { TopMost = true; Activate(); BringToFront(); TopMost = false; };

        // Sol Marka Paneli
        var leftPanel = new Panel
        {
            Dock = DockStyle.Left,
            Width = 310,
            BackColor = Color.FromArgb(15, 23, 42)
        };

        var accent = new Panel { Dock = DockStyle.Top, Height = 5, BackColor = UiTheme.Primary };
        var pic = new PictureEdit
        {
            Bounds = new Rectangle(34, 60, 56, 56),
            Properties = { ShowMenu = false, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder, SizeMode = DevExpress.XtraEditors.Controls.PictureSizeMode.Squeeze },
            BackColor = Color.Transparent
        };
        pic.SvgImage = SvgIconHelper.Get("hotel", "#60A5FA");

        var lblBrand = new LabelControl
        {
            Text = "GRAND HORIZON\nOTEL YÖNETİM",
            Location = new Point(34, 130),
            Appearance = { Font = new Font("Segoe UI Semibold", 18f, FontStyle.Bold), ForeColor = Color.White }
        };

        var lblDesc = new LabelControl
        {
            Text = "Resepsiyon, rezervasyon, kat hizmetleri,\nfolio ve raporlama tek merkezde.",
            Location = new Point(34, 210),
            Appearance = { Font = new Font("Segoe UI", 9.5f), ForeColor = Color.FromArgb(148, 163, 184) }
        };

        var lblQuick = new LabelControl
        {
            Text = "HIZLI TEST HESAPLARI",
            Location = new Point(34, 285),
            Appearance = { Font = new Font("Segoe UI Semibold", 8f, FontStyle.Bold), ForeColor = Color.FromArgb(96, 165, 250) }
        };

        var btnAdmin = CreateQuickBtn("Yönetici (admin)", 34, 310, () => Fill("admin", "admin123"));
        var btnRec = CreateQuickBtn("Resepsiyon (resepsiyon)", 34, 344, () => Fill("resepsiyon", "res123"));
        var btnHk = CreateQuickBtn("Housekeeping (housekeeping)", 34, 378, () => Fill("housekeeping", "hk123"));

        leftPanel.Controls.AddRange(new Control[] { accent, pic, lblBrand, lblDesc, lblQuick, btnAdmin, btnRec, btnHk });

        // Sağ Giriş Formu
        var rightPanel = new PanelControl
        {
            Dock = DockStyle.Fill,
            BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder,
            Padding = new Padding(44, 56, 44, 32)
        };

        var lblWelcome = new LabelControl
        {
            Text = "Hoş Geldiniz",
            Location = new Point(44, 54),
            Appearance = { Font = new Font("Segoe UI Semibold", 20f, FontStyle.Bold) }
        };
        var lblSub = new LabelControl
        {
            Text = "Devam etmek için kullanıcı bilgilerinizi giriniz.",
            Location = new Point(46, 94),
            Appearance = { Font = new Font("Segoe UI", 9.5f), ForeColor = Color.Gray }
        };

        var lblUser = new LabelControl
        {
            Text = "Kullanıcı Adı",
            Location = new Point(46, 142),
            Appearance = { Font = new Font("Segoe UI Semibold", 9f, FontStyle.Bold) }
        };
        _txtUsername = new TextEdit
        {
            Location = new Point(46, 166),
            Size = new Size(358, 34),
            Properties = { NullValuePrompt = "Örn: admin", AutoHeight = false }
        };
        _txtUsername.Properties.Appearance.Font = new Font("Segoe UI", 10.5f);

        var lblPass = new LabelControl
        {
            Text = "Şifre",
            Location = new Point(46, 214),
            Appearance = { Font = new Font("Segoe UI Semibold", 9f, FontStyle.Bold) }
        };
        _txtPassword = new TextEdit
        {
            Location = new Point(46, 238),
            Size = new Size(358, 34),
            Properties = { NullValuePrompt = "Şifrenizi giriniz", PasswordChar = '●', AutoHeight = false }
        };
        _txtPassword.Properties.Appearance.Font = new Font("Segoe UI", 10.5f);

        _chkShowPassword = new CheckEdit
        {
            Text = "Şifreyi göster",
            Location = new Point(46, 282),
            Width = 140
        };
        _chkShowPassword.CheckedChanged += (s, e) =>
            _txtPassword.Properties.PasswordChar = _chkShowPassword.Checked ? '\0' : '●';

        _lblError = new LabelControl
        {
            Text = "",
            Location = new Point(46, 308),
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Width = 358,
            Appearance = { Font = new Font("Segoe UI", 8.75f), ForeColor = UiTheme.Occupied }
        };

        _btnLogin = new SimpleButton
        {
            Text = "SİSTEME GİRİŞ YAP",
            Location = new Point(46, 344),
            Size = new Size(358, 42),
            Appearance =
            {
                BackColor = UiTheme.Primary,
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 10f, FontStyle.Bold)
            },
            AppearanceHovered = { BackColor = UiTheme.PrimaryDark },
            AllowFocus = true
        };
        _btnLogin.LookAndFeel.UseDefaultLookAndFeel = false;
        _btnLogin.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        _btnLogin.Click += async (s, e) => await DoLoginAsync();

        rightPanel.Controls.AddRange(new Control[]
        {
            lblWelcome, lblSub, lblUser, _txtUsername, lblPass, _txtPassword, _chkShowPassword, _lblError, _btnLogin
        });

        Controls.Add(rightPanel);
        Controls.Add(leftPanel);

        AcceptButton = _btnLogin;
        _txtUsername.Text = "admin";
        _txtPassword.Text = "admin123";
    }

    private SimpleButton CreateQuickBtn(string text, int x, int y, Action onClick)
    {
        var btn = new SimpleButton
        {
            Text = text,
            Location = new Point(x, y),
            Size = new Size(242, 28),
            AllowFocus = false
        };
        btn.LookAndFeel.UseDefaultLookAndFeel = false;
        btn.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        btn.Appearance.BackColor = Color.FromArgb(30, 41, 59);
        btn.Appearance.ForeColor = Color.FromArgb(226, 232, 240);
        btn.Appearance.BorderColor = Color.FromArgb(51, 65, 85);
        btn.Appearance.Font = new Font("Segoe UI", 8.5f);
        btn.Click += (s, e) => onClick();
        return btn;
    }

    private void Fill(string u, string p)
    {
        _txtUsername.Text = u;
        _txtPassword.Text = p;
        _lblError.Text = "";
    }

    private async Task DoLoginAsync()
    {
        _lblError.Text = "";
        _btnLogin.Enabled = false;
        _btnLogin.Text = "Doğrulanıyor...";

        try
        {
            var res = await _services.Auth.LoginAsync(_txtUsername.Text, _txtPassword.Text);
            if (!res.Success)
            {
                _lblError.Text = res.Message;
                return;
            }
            DialogResult = DialogResult.OK;
            Close();
        }
        finally
        {
            _btnLogin.Enabled = true;
            _btnLogin.Text = "SİSTEME GİRİŞ YAP";
        }
    }
}
