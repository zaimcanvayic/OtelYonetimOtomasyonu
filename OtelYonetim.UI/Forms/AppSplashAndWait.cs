using System.Drawing;
using DevExpress.XtraEditors;
using DevExpress.XtraSplashScreen;
using DevExpress.XtraWaitForm;
using OtelYonetim.UI.Helpers;

namespace OtelYonetim.UI.Forms;

public class AppSplashScreen : SplashScreen
{
    private readonly LabelControl _lblStatus;
    private readonly MarqueeProgressBarControl _progress;

    public AppSplashScreen()
    {
        Size = new Size(480, 260);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.None;
        BackColor = Color.FromArgb(15, 23, 42); // Slate 900

        var accent = new Panel
        {
            Dock = DockStyle.Top,
            Height = 5,
            BackColor = UiTheme.Primary
        };

        var pic = new PictureEdit
        {
            Bounds = new Rectangle(36, 48, 56, 56),
            Properties = { ShowMenu = false, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder, SizeMode = DevExpress.XtraEditors.Controls.PictureSizeMode.Squeeze },
            BackColor = Color.Transparent
        };
        pic.SvgImage = SvgIconHelper.Get("hotel", "#60A5FA");

        var lblBrand = new LabelControl
        {
            Text = "GRAND HORIZON OTEL",
            Location = new Point(108, 48),
            Appearance = { Font = new Font("Segoe UI Semibold", 18f, FontStyle.Bold), ForeColor = Color.White }
        };

        var lblSub = new LabelControl
        {
            Text = "Profesyonel Otel Yönetim Otomasyonu  •  v1.0",
            Location = new Point(108, 84),
            Appearance = { Font = new Font("Segoe UI", 9.5f), ForeColor = Color.FromArgb(148, 163, 184) }
        };

        _progress = new MarqueeProgressBarControl
        {
            Location = new Point(36, 175),
            Size = new Size(408, 14),
            Properties = { Stopped = false, ShowTitle = false, ProgressViewStyle = DevExpress.XtraEditors.Controls.ProgressViewStyle.Solid }
        };

        _lblStatus = new LabelControl
        {
            Text = "Sistem başlatılıyor...",
            Location = new Point(36, 200),
            Appearance = { Font = new Font("Segoe UI", 9f), ForeColor = Color.FromArgb(203, 213, 225) }
        };

        var lblCopy = new LabelControl
        {
            Text = ".NET 8  •  DevExpress WinForms  •  SQLite",
            Location = new Point(36, 228),
            Appearance = { Font = new Font("Segoe UI", 8f), ForeColor = Color.FromArgb(100, 116, 139) }
        };

        Controls.AddRange(new Control[] { accent, pic, lblBrand, lblSub, _progress, _lblStatus, lblCopy });
    }

    public override void ProcessCommand(Enum cmd, object arg)
    {
        base.ProcessCommand(cmd, arg);
        if (arg is string msg)
            _lblStatus.Text = msg;
    }
}

public class AppWaitForm : WaitForm
{
    private readonly ProgressPanel _panel;

    public AppWaitForm()
    {
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(310, 74);
        StartPosition = FormStartPosition.CenterParent;
        ShowOnTopMode = ShowFormOnTopMode.AboveParent;

        _panel = new ProgressPanel
        {
            Dock = DockStyle.Fill,
            Caption = "Lütfen Bekleyiniz",
            Description = "İşlem gerçekleştiriliyor...",
            WaitAnimationType = DevExpress.Utils.Animation.WaitingAnimatorType.Ring,
            BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple
        };
        Controls.Add(_panel);
    }

    public override void SetCaption(string caption)
    {
        base.SetCaption(caption);
        _panel.Caption = caption;
    }

    public override void SetDescription(string description)
    {
        base.SetDescription(description);
        _panel.Description = description;
    }
}
