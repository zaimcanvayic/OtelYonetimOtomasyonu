using System.Drawing;
using DevExpress.Drawing;
using DevExpress.Drawing.Printing;
using DevExpress.XtraPrinting;
using DevExpress.XtraReports.UI;
using OtelYonetim.Entities.DTOs;
using OtelYonetim.Entities.Enums;

namespace OtelYonetim.UI.Reports;

public static class ReportBuilder
{
    public static XtraReport BuildInvoiceReport(InvoicePrintDto dto)
    {
        var report = new XtraReport
        {
            Margins = new DXMargins(40, 40, 40, 40),
            PageWidth = 827,
            PageHeight = 1169,
            PaperKind = DXPaperKind.A4
        };

        var header = new ReportHeaderBand { HeightF = 210 };
        var detail = new DetailBand { HeightF = 26 };
        var footer = new ReportFooterBand { HeightF = 180 };
        var pageFooter = new PageFooterBand { HeightF = 30 };

        report.Bands.AddRange(new Band[] { header, detail, footer, pageFooter });

        // Header - Otel Bilgileri
        header.Controls.Add(new XRPanel
        {
            BoundsF = new RectangleF(0, 0, 747, 6),
            BackColor = Color.FromArgb(37, 99, 235)
        });

        header.Controls.Add(Label(dto.HotelName.ToUpperInvariant(), 0, 16, 440, 28, 16, true, Color.FromArgb(15, 23, 42)));
        header.Controls.Add(Label($"{dto.HotelAddress}\nTel: {dto.HotelPhone}  |  E-posta: {dto.HotelEmail}\nVergi Dairesi: {dto.TaxOffice}  |  VKN: {dto.TaxNumber}", 0, 46, 440, 56, 8.5f, false, Color.FromArgb(71, 85, 105)));

        header.Controls.Add(Label("FATURA / FOLYO ÖZETİ", 460, 16, 287, 26, 13, true, Color.FromArgb(37, 99, 235), TextAlignment.TopRight));
        header.Controls.Add(Label($"Fatura No: {dto.InvoiceNumber}\nTarih: {dto.IssueDate:dd.MM.yyyy HH:mm}\nRez. Kodu: {dto.ReservationCode}", 460, 44, 287, 54, 9f, false, Color.FromArgb(30, 41, 59), TextAlignment.TopRight));

        // Misafir & Konaklama Kartı
        var infoBox = new XRPanel
        {
            BoundsF = new RectangleF(0, 110, 747, 64),
            BackColor = Color.FromArgb(248, 250, 252),
            Borders = BorderSide.All,
            BorderColor = Color.FromArgb(226, 232, 240)
        };
        infoBox.Controls.Add(Label("MİSAFİR BİLGİLERİ", 12, 8, 350, 16, 8, true, Color.FromArgb(100, 116, 139)));
        infoBox.Controls.Add(Label($"{dto.GuestName}  (TC/Pasaport: {dto.GuestIdentity})\nTel: {dto.GuestPhone}  |  {dto.GuestAddress}", 12, 24, 370, 34, 9, false, Color.FromArgb(15, 23, 42)));

        infoBox.Controls.Add(Label("KONAKLAMA DETAYI", 400, 8, 335, 16, 8, true, Color.FromArgb(100, 116, 139)));
        infoBox.Controls.Add(Label($"Oda: {dto.RoomNumber} ({dto.RoomTypeName})  |  {dto.BoardTypeDisplay}\nGiriş: {dto.CheckInDate:dd.MM.yyyy}  —  Çıkış: {dto.CheckOutDate:dd.MM.yyyy} ({dto.Nights} gece)", 400, 24, 335, 34, 9, false, Color.FromArgb(15, 23, 42)));
        header.Controls.Add(infoBox);

        // Tablo Başlığı
        var tblHeader = new XRTable { BoundsF = new RectangleF(0, 184, 747, 26), BackColor = Color.FromArgb(30, 41, 59), ForeColor = Color.White };
        var hr = new XRTableRow();
        hr.Cells.Add(Cell("Tarih", 90, TextAlignment.MiddleLeft, true));
        hr.Cells.Add(Cell("Açıklama", 297, TextAlignment.MiddleLeft, true));
        hr.Cells.Add(Cell("Miktar", 60, TextAlignment.MiddleCenter, true));
        hr.Cells.Add(Cell("Birim Fiyat", 95, TextAlignment.MiddleRight, true));
        hr.Cells.Add(Cell("KDV %", 55, TextAlignment.MiddleCenter, true));
        hr.Cells.Add(Cell("Tutar (₺)", 150, TextAlignment.MiddleRight, true));
        tblHeader.Rows.Add(hr);
        header.Controls.Add(tblHeader);

        // Detay satırları (Manuel olarak alt tabloya doldur)
        report.DataSource = dto.Items;
        var tblDetail = new XRTable { BoundsF = new RectangleF(0, 0, 747, 26), Borders = BorderSide.Bottom, BorderColor = Color.FromArgb(226, 232, 240) };
        var dr = new XRTableRow();
        dr.Cells.Add(BoundCell("[TransactionDate]", 90, TextAlignment.MiddleLeft, "{0:dd.MM.yyyy}"));
        dr.Cells.Add(BoundCell("[Description]", 297, TextAlignment.MiddleLeft));
        dr.Cells.Add(BoundCell("[Quantity]", 60, TextAlignment.MiddleCenter, "{0:N1}"));
        dr.Cells.Add(BoundCell("[UnitPrice]", 95, TextAlignment.MiddleRight, "{0:N2} ₺"));
        dr.Cells.Add(BoundCell("[VatRate]", 55, TextAlignment.MiddleCenter, "%{0:N0}"));
        dr.Cells.Add(BoundCell("[TotalAmount]", 150, TextAlignment.MiddleRight, "{0:N2} ₺"));
        tblDetail.Rows.Add(dr);
        detail.Controls.Add(tblDetail);

        // Footer Özet
        var summary = new XRPanel
        {
            BoundsF = new RectangleF(450, 14, 297, 136),
            BackColor = Color.FromArgb(248, 250, 252),
            Borders = BorderSide.All,
            BorderColor = Color.FromArgb(203, 213, 225)
        };
        summary.Controls.Add(Label($"Ara Toplam (KDV Hariç):", 12, 10, 150, 20, 9, false, Color.FromArgb(71, 85, 105)));
        summary.Controls.Add(Label($"{dto.SubTotal:N2} ₺", 162, 10, 123, 20, 9, true, Color.FromArgb(15, 23, 42), TextAlignment.TopRight));

        summary.Controls.Add(Label($"Toplam KDV:", 12, 32, 150, 20, 9, false, Color.FromArgb(71, 85, 105)));
        summary.Controls.Add(Label($"{dto.VatAmount:N2} ₺", 162, 32, 123, 20, 9, true, Color.FromArgb(15, 23, 42), TextAlignment.TopRight));

        summary.Controls.Add(Label($"İndirim:", 12, 54, 150, 20, 9, false, Color.FromArgb(71, 85, 105)));
        summary.Controls.Add(Label($"-{dto.DiscountAmount:N2} ₺", 162, 54, 123, 20, 9, true, Color.FromArgb(220, 38, 38), TextAlignment.TopRight));

        summary.Controls.Add(Label($"GENEL TOPLAM:", 12, 80, 150, 22, 10, true, Color.FromArgb(37, 99, 235)));
        summary.Controls.Add(Label($"{dto.GrandTotal:N2} ₺", 162, 80, 123, 22, 10.5f, true, Color.FromArgb(37, 99, 235), TextAlignment.TopRight));

        summary.Controls.Add(Label($"Ödenen: {dto.TotalPaid:N2} ₺   |   Kalan: {dto.Balance:N2} ₺", 12, 108, 273, 20, 8.75f, true, dto.Balance > 0 ? Color.FromArgb(220, 38, 38) : Color.FromArgb(22, 163, 74), TextAlignment.TopRight));
        footer.Controls.Add(summary);

        // Sol tarafta Ödeme Özeti
        var payText = dto.Payments.Count == 0
            ? "Henüz ödeme kaydı bulunmamaktadır."
            : string.Join("\n", dto.Payments.Select(p => $"• {p.PaymentDate:dd.MM.yyyy} - {p.Method.ToTurkish()} ({p.PaymentType.ToTurkish()}): {p.Amount:N2} ₺"));
        footer.Controls.Add(Label("ÖDEME GEÇMİŞİ", 0, 14, 420, 18, 9, true, Color.FromArgb(100, 116, 139)));
        footer.Controls.Add(Label(payText, 0, 34, 420, 110, 8.5f, false, Color.FromArgb(51, 65, 85)));

        footer.Controls.Add(Label("Bizi tercih ettiğiniz için teşekkür ederiz. — Grand Horizon Otel", 0, 158, 747, 18, 8.5f, false, Color.Gray, TextAlignment.MiddleCenter));

        pageFooter.Controls.Add(Label($"Yazdırma Tarihi: {DateTime.Now:dd.MM.yyyy HH:mm}", 0, 6, 400, 18, 8, false, Color.Gray));
        var pageInfo = new XRPageInfo
        {
            BoundsF = new RectangleF(547, 6, 200, 18),
            TextAlignment = TextAlignment.TopRight,
            Font = new DXFont("Segoe UI", 8),
            ForeColor = Color.Gray,
            TextFormatString = "Sayfa {0} / {1}"
        };
        pageFooter.Controls.Add(pageInfo);

        return report;
    }

    public static XtraReport BuildSimpleTableReport<T>(
        string title,
        string subtitle,
        List<T> data,
        (string Header, string Property, float Width, TextAlignment Align, string? Format)[] columns)
    {
        var report = new XtraReport
        {
            Margins = new DXMargins(30, 30, 30, 30),
            Landscape = columns.Sum(c => c.Width) > 740,
            DataSource = data
        };

        float totalW = columns.Sum(c => c.Width);
        var header = new ReportHeaderBand { HeightF = 92 };
        var detail = new DetailBand { HeightF = 24 };
        var pageFooter = new PageFooterBand { HeightF = 26 };
        report.Bands.AddRange(new Band[] { header, detail, pageFooter });

        header.Controls.Add(Label(title, 0, 4, totalW, 28, 15, true, Color.FromArgb(15, 23, 42)));
        header.Controls.Add(Label(subtitle, 0, 32, totalW, 20, 9, false, Color.Gray));

        var tblH = new XRTable { BoundsF = new RectangleF(0, 64, totalW, 26), BackColor = Color.FromArgb(37, 99, 235), ForeColor = Color.White };
        var hr = new XRTableRow();
        foreach (var col in columns) hr.Cells.Add(Cell(col.Header, col.Width, col.Align, true));
        tblH.Rows.Add(hr);
        header.Controls.Add(tblH);

        var tblD = new XRTable { BoundsF = new RectangleF(0, 0, totalW, 24), Borders = BorderSide.Bottom, BorderColor = Color.FromArgb(226, 232, 240) };
        var dr = new XRTableRow();
        foreach (var col in columns) dr.Cells.Add(BoundCell($"[{col.Property}]", col.Width, col.Align, col.Format));
        tblD.Rows.Add(dr);
        detail.Controls.Add(tblD);

        pageFooter.Controls.Add(Label($"Oluşturma: {DateTime.Now:dd.MM.yyyy HH:mm}  |  Toplam Kayıt: {data.Count}", 0, 4, 420, 18, 8, false, Color.Gray));
        return report;
    }

    private static XRLabel Label(string text, float x, float y, float w, float h, float fontSize, bool bold, Color color, TextAlignment align = TextAlignment.TopLeft) =>
        new()
        {
            Text = text,
            BoundsF = new RectangleF(x, y, w, h),
            Font = new DXFont("Segoe UI", fontSize, bold ? DXFontStyle.Bold : DXFontStyle.Regular),
            ForeColor = color,
            TextAlignment = align,
            Multiline = true
        };

    private static XRTableCell Cell(string text, float width, TextAlignment align, bool bold) =>
        new()
        {
            Text = text,
            WidthF = width,
            TextAlignment = align,
            Padding = new PaddingInfo(6, 6, 2, 2),
            Font = new DXFont("Segoe UI", 8.75f, bold ? DXFontStyle.Bold : DXFontStyle.Regular)
        };

    private static XRTableCell BoundCell(string expression, float width, TextAlignment align, string? format = null)
    {
        var c = new XRTableCell
        {
            WidthF = width,
            TextAlignment = align,
            Padding = new PaddingInfo(6, 6, 2, 2),
            Font = new DXFont("Segoe UI", 8.5f),
            TextFormatString = format ?? ""
        };
        c.ExpressionBindings.Add(new ExpressionBinding("BeforePrint", "Text", expression));
        return c;
    }
}
