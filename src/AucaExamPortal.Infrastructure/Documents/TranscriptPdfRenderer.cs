using AucaExamPortal.Application;
using AucaExamPortal.Application.Results;
using QRCoder;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace AucaExamPortal.Infrastructure.Documents;

internal sealed class TranscriptPdfRenderer : ITranscriptPdfRenderer
{
    private const string Navy = "#0f2b4a";
    private const string Muted = "#525d70";
    private const string Rule = "#d6dce5";

    static TranscriptPdfRenderer()
    {
        // QuestPDF is free under its Community license for academic and small projects.
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] Render(TranscriptDocumentDto transcript, string verificationUrl)
    {
        var qrCode = new PngByteQRCode(QRCodeGenerator.GenerateQrCode(verificationUrl, QRCodeGenerator.ECCLevel.M)).GetGraphic(10);

        return Document.Create(document => document.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(40);
            page.DefaultTextStyle(text => text.FontSize(10).FontColor("#19212e"));

            page.Header().Column(header =>
            {
                header.Item().Text("Adventist University of Central Africa").FontSize(16).Bold().FontColor(Navy);
                header.Item().Text("Examination transcript").FontSize(12).FontColor(Muted);
                header.Item().PaddingTop(8).LineHorizontal(2).LineColor(Navy);
            });

            page.Content().PaddingTop(16).Column(content =>
            {
                content.Spacing(14);
                content.Item().Row(row =>
                {
                    row.RelativeItem().Column(student =>
                    {
                        student.Item().Text(transcript.StudentName).FontSize(13).SemiBold();
                        student.Item().Text($"Student number {transcript.StudentNumber}").FontColor(Muted);
                        student.Item().Text($"Issued {KigaliTime.FormatDate(transcript.IssuedAt)}").FontColor(Muted);
                    });
                    row.ConstantItem(90).Image(qrCode);
                });

                content.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.ConstantColumn(70);
                        columns.RelativeColumn(3);
                        columns.RelativeColumn(2);
                        columns.ConstantColumn(45);
                        columns.ConstantColumn(55);
                        columns.ConstantColumn(40);
                    });

                    table.Header(row =>
                    {
                        foreach (var heading in new[] { "Code", "Course", "Exam" })
                        {
                            row.Cell().BorderBottom(1).BorderColor(Navy).PaddingVertical(4).Text(heading).SemiBold().FontColor(Muted);
                        }

                        row.Cell().BorderBottom(1).BorderColor(Navy).PaddingVertical(4).AlignRight().Text("Credits").SemiBold().FontColor(Muted);
                        row.Cell().BorderBottom(1).BorderColor(Navy).PaddingVertical(4).AlignRight().Text("Mark").SemiBold().FontColor(Muted);
                        row.Cell().BorderBottom(1).BorderColor(Navy).PaddingVertical(4).AlignCenter().Text("Grade").SemiBold().FontColor(Muted);
                    });

                    foreach (var line in transcript.Lines)
                    {
                        table.Cell().BorderBottom(1).BorderColor(Rule).PaddingVertical(4).Text(line.CourseCode);
                        table.Cell().BorderBottom(1).BorderColor(Rule).PaddingVertical(4).Text(line.CourseTitle);
                        table.Cell().BorderBottom(1).BorderColor(Rule).PaddingVertical(4).Text($"{line.SessionTitle}, {KigaliTime.FormatDate(line.SatOn)}");
                        table.Cell().BorderBottom(1).BorderColor(Rule).PaddingVertical(4).AlignRight().Text(line.Credits.ToString());
                        table.Cell().BorderBottom(1).BorderColor(Rule).PaddingVertical(4).AlignRight().Text($"{line.Percentage:0.0}%");
                        table.Cell().BorderBottom(1).BorderColor(Rule).PaddingVertical(4).AlignCenter().Text(line.Grade).SemiBold();
                    }
                });
            });

            page.Footer().Column(footer =>
            {
                footer.Item().LineHorizontal(1).LineColor(Rule);
                footer.Item().PaddingTop(6).Text(text =>
                {
                    text.Span("Verify this transcript by scanning the QR code or entering code ").FontColor(Muted);
                    text.Span(transcript.VerificationCode).SemiBold();
                    text.Span($" at {verificationUrl.Split('?')[0]}").FontColor(Muted);
                });
            });
        })).GeneratePdf();
    }
}
