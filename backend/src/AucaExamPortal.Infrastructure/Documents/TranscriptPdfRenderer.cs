using AucaExamPortal.Application;
using AucaExamPortal.Application.Results;
using QRCoder;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace AucaExamPortal.Infrastructure.Documents;

internal sealed class TranscriptPdfRenderer : ITranscriptPdfRenderer
{
    // The portal's design tokens, repeated here because a PDF cannot read the website's stylesheet.
    private const string Navy = "#0f2b4a";
    private const string Ink = "#19212e";
    private const string Muted = "#525d70";
    private const string Rule = "#d6dce5";
    private const string Panel = "#f4f6f9";

    static TranscriptPdfRenderer()
    {
        // QuestPDF is free under its Community license for academic and small projects.
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] Render(TranscriptDocumentDto transcript, string verificationUrl, string institutionName, byte[] logo)
    {
        var qrCode = new PngByteQRCode(QRCodeGenerator.GenerateQrCode(verificationUrl, QRCodeGenerator.ECCLevel.M)).GetGraphic(10);
        var verifyPage = verificationUrl.Split('?')[0];

        return Document.Create(document => document.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(40);
            page.DefaultTextStyle(text => text.FontSize(10).FontColor(Ink));

            page.Header().Column(header =>
            {
                header.Item().Row(row =>
                {
                    row.ConstantItem(56).Image(logo);
                    row.RelativeItem().PaddingLeft(12).AlignMiddle().Column(title =>
                    {
                        title.Item().Text(institutionName).FontSize(16).Bold().FontColor(Navy);
                        title.Item().Text("Official examination transcript").FontSize(12).FontColor(Muted);
                    });
                    row.ConstantItem(86).Column(qr =>
                    {
                        qr.Item().Image(qrCode);
                        qr.Item().AlignCenter().Text("Scan to verify").FontSize(8).FontColor(Muted);
                    });
                });
                header.Item().PaddingTop(8).LineHorizontal(2).LineColor(Navy);
            });

            page.Content().PaddingTop(16).Column(content =>
            {
                content.Spacing(16);

                // Who the transcript belongs to, in a box an admissions officer finds at a glance.
                content.Item().Background(Panel).Border(1).BorderColor(Rule).Padding(12).Row(row =>
                {
                    void Fact(string label, string value) => row.RelativeItem().Column(fact =>
                    {
                        fact.Item().Text(label.ToUpperInvariant()).FontSize(7).SemiBold().FontColor(Muted);
                        fact.Item().Text(value).FontSize(11).SemiBold();
                    });
                    Fact("Student", transcript.StudentName);
                    Fact("Student number", transcript.StudentNumber ?? "None");
                    Fact("Issued", KigaliTime.FormatDate(transcript.IssuedAt));
                    Fact("Verification code", transcript.VerificationCode);
                });

                content.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.ConstantColumn(62);
                        columns.RelativeColumn(3);
                        columns.RelativeColumn(2);
                        columns.ConstantColumn(42);
                        columns.ConstantColumn(50);
                        columns.ConstantColumn(40);
                    });

                    table.Header(row =>
                    {
                        void Heading(string text, bool right = false, bool centre = false)
                        {
                            var cell = row.Cell().Background(Navy).PaddingVertical(5).PaddingHorizontal(4);
                            var aligned = right ? cell.AlignRight() : centre ? cell.AlignCenter() : cell;
                            aligned.Text(text).FontSize(9).SemiBold().FontColor(Colors.White);
                        }

                        Heading("Code");
                        Heading("Course");
                        Heading("Exam");
                        Heading("Credits", right: true);
                        Heading("Mark", right: true);
                        Heading("Grade", centre: true);
                    });

                    var shade = false;
                    foreach (var line in transcript.Lines)
                    {
                        Color background = shade ? Panel : Colors.White;
                        shade = !shade;
                        IContainer Cell() => table.Cell().ShowEntire().Background(background).BorderBottom(1).BorderColor(Rule).PaddingVertical(5).PaddingHorizontal(4);
                        Cell().Text(line.CourseCode).SemiBold();
                        Cell().Text(line.CourseTitle);
                        Cell().Text($"{line.SessionTitle}, {KigaliTime.FormatDate(line.SatOn)}").FontColor(Muted);
                        Cell().AlignRight().Text(line.Credits.ToString(System.Globalization.CultureInfo.InvariantCulture));
                        Cell().AlignRight().Text($"{line.Percentage:0.0}%");
                        Cell().AlignCenter().Text(line.Grade).Bold();
                    }
                });

                content.Item().Row(row =>
                {
                    row.RelativeItem().Text($"Grade key: {TranscriptDocumentDto.GradeKey}, following the AUCA Academic Regulations.").FontSize(8).FontColor(Muted);
                    row.ConstantItem(190).Border(1).BorderColor(Rule).Padding(10).Column(summary =>
                    {
                        summary.Spacing(3);
                        void Line(string label, string value) => summary.Item().Row(r =>
                        {
                            r.RelativeItem().Text(label).FontColor(Muted);
                            r.AutoItem().Text(value).SemiBold();
                        });
                        Line("Exam results", transcript.Lines.Count.ToString(System.Globalization.CultureInfo.InvariantCulture));
                        Line("Credits represented", transcript.TotalCredits.ToString(System.Globalization.CultureInfo.InvariantCulture));
                        Line("Credit weighted average", $"{transcript.WeightedAverage:0.0}%");
                        Line("Summary grade", transcript.OverallGrade);
                    });
                });

                content.Item().Background(Panel).Padding(10).Text(text =>
                {
                    text.Span("How to check this transcript: ").SemiBold().FontColor(Navy);
                    text.Span("scan the QR code, or open ").FontColor(Ink);
                    text.Span(verifyPage).SemiBold();
                    text.Span(" and enter code ").FontColor(Ink);
                    text.Span(transcript.VerificationCode).SemiBold();
                    text.Span(". Check that the page says Genuine and compare the student details and every result with this document. A valid code alone does not verify an altered copy.").FontColor(Ink);
                });
            });

            page.Footer().Column(footer =>
            {
                footer.Item().LineHorizontal(1).LineColor(Rule);
                footer.Item().PaddingTop(6).Row(row =>
                {
                    row.RelativeItem().Text($"Issued by the {institutionName} exam portal on {KigaliTime.FormatDate(transcript.IssuedAt)}. Code {transcript.VerificationCode}.")
                        .FontSize(8).FontColor(Muted);
                    row.AutoItem().Text(text =>
                    {
                        text.DefaultTextStyle(style => style.FontSize(8).FontColor(Muted));
                        text.Span("Page ");
                        text.CurrentPageNumber();
                        text.Span(" of ");
                        text.TotalPages();
                    });
                });
            });
        })).GeneratePdf();
    }
}
