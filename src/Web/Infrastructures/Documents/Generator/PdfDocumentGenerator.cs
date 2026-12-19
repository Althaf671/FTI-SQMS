using FTI.SQMS.Web.SharedKernel.Interfaces;
using FTI.SQMS.Web.Modules.Analytics.Models;
using FTI.SQMS.Web.SharedKernel.Models.Storages;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;

namespace FTI.SQMS.Web.Infrastructures.Documents.Generator;

internal sealed class PdfDocumentGenerator : IQueueReportPdfGenerator
{
    public Task<GeneratedDocumentResponse> GenerateAsync(
        QueueReportResponse report,
        CancellationToken cancellationToken)
    {
        var document = new Document();
        document.Info.Title = $"Laporan Rekap Antrean - {report.DepartmentLabel}";
        document.Info.Author = "FTI-SQMS Universitas Andalas";
        document.Styles["Normal"]!.Font.Name = "TimelessSans";

        var section = document.AddSection();
        section.PageSetup.PageFormat = PageFormat.A4;
        section.PageSetup.Orientation = Orientation.Portrait;
        section.PageSetup.LeftMargin = Unit.FromCentimeter(1.8);
        section.PageSetup.RightMargin = Unit.FromCentimeter(1.8);
        section.PageSetup.TopMargin = Unit.FromCentimeter(1.8);
        section.PageSetup.BottomMargin = Unit.FromCentimeter(1.8);

        var title = section.AddParagraph("FTI-SQMS — Laporan Rekap Layanan Antrean");
        title.Format.Font.Size = 15;
        title.Format.Font.Bold = true;
        title.Format.SpaceAfter = Unit.FromPoint(4);

        var subtitle = section.AddParagraph(
            $"Program Studi: {report.DepartmentLabel}  |  Periode: {report.RangeDays} Hari Terakhir  |  Dicetak: {DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(7)):dd MMM yyyy HH:mm} WIB");
        subtitle.Format.Font.Size = 9;
        subtitle.Format.Font.Color = Colors.Gray;
        subtitle.Format.SpaceAfter = Unit.FromPoint(14);

        var summary = section.AddParagraph(
            $"Total Pengunjung: {report.TotalTickets}   |   Selesai: {report.CompletedCount} ({report.CompletionRatePercent:0.0}%)   |   Rata-rata Layanan: {report.AverageServiceMinutes:0.0} mnt   |   Jam Tersibuk: {report.PeakHourLabel}");
        summary.Format.Font.Size = 9.5;
        summary.Format.Font.Bold = true;
        summary.Format.SpaceAfter = Unit.FromPoint(14);

        var table = section.AddTable();
        table.Borders.Width = 0.5;
        table.Borders.Color = Color.FromRgb(220, 220, 224);

        table.AddColumn(Unit.FromCentimeter(2.8));
        table.AddColumn(Unit.FromCentimeter(4.8));
        table.AddColumn(Unit.FromCentimeter(2.3));
        table.AddColumn(Unit.FromCentimeter(2.2));
        table.AddColumn(Unit.FromCentimeter(2.6));
        table.AddColumn(Unit.FromCentimeter(2.7));

        var headerRow = table.AddRow();
        headerRow.HeadingFormat = true;
        headerRow.Shading.Color = Color.FromRgb(244, 245, 247);
        headerRow.Format.Font.Bold = true;
        headerRow.Format.Font.Size = 8.5;

        headerRow.Cells[0].AddParagraph("Tanggal");
        headerRow.Cells[1].AddParagraph("Program Studi");
        headerRow.Cells[2].AddParagraph("Total").Format.Alignment = ParagraphAlignment.Right;
        headerRow.Cells[3].AddParagraph("Selesai").Format.Alignment = ParagraphAlignment.Right;
        headerRow.Cells[4].AddParagraph("Lewat/Batal").Format.Alignment = ParagraphAlignment.Right;
        headerRow.Cells[5].AddParagraph("Avg Durasi").Format.Alignment = ParagraphAlignment.Right;

        if (report.DailyRows.Count == 0)
        {
            var emptyRow = table.AddRow();
            emptyRow.Cells[0].MergeRight = 5;
            var p = emptyRow.Cells[0].AddParagraph("Belum ada data antrean pada periode ini.");
            p.Format.Alignment = ParagraphAlignment.Center;
            p.Format.Font.Size = 9;
            p.Format.Font.Color = Colors.Gray;
        }
        else
        {
            foreach (var row in report.DailyRows)
            {
                var dataRow = table.AddRow();
                dataRow.Format.Font.Size = 8.5;
                dataRow.Cells[0].AddParagraph(row.Date.ToString("dd MMM yyyy"));
                dataRow.Cells[1].AddParagraph($"{row.DepartmentName} ({row.DepartmentCode})");
                dataRow.Cells[2].AddParagraph(row.TotalTickets.ToString()).Format.Alignment = ParagraphAlignment.Right;
                dataRow.Cells[3].AddParagraph(row.CompletedCount.ToString()).Format.Alignment = ParagraphAlignment.Right;
                dataRow.Cells[4].AddParagraph(row.SkippedOrCancelledCount.ToString()).Format.Alignment = ParagraphAlignment.Right;
                dataRow.Cells[5].AddParagraph($"{row.AverageServiceMinutes:0.0} mnt").Format.Alignment = ParagraphAlignment.Right;
            }
        }

        var renderer = new PdfDocumentRenderer
        {
            Document = document
        };
        renderer.RenderDocument();

        var stream = new MemoryStream();
        renderer.PdfDocument.Save(stream, closeStream: false);
        stream.Position = 0;

        var fileName = $"rekap-antrean-{report.DepartmentFilter.ToLowerInvariant()}-{DateTime.Now:yyyyMMdd}.pdf";

        return Task.FromResult(new GeneratedDocumentResponse
        {
            Content = stream,
            FileName = fileName,
            ContentType = "application/pdf"
        });
    }
}
