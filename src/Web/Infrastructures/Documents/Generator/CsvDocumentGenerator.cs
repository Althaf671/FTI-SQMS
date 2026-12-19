using System.Text;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using FTI.SQMS.Web.Modules.Analytics.Models;
using FTI.SQMS.Web.SharedKernel.Models.Storages;

namespace FTI.SQMS.Web.Infrastructures.Documents.Generator;

internal sealed class CsvDocumentGenerator : IQueueReportCsvGenerator
{
    public Task<GeneratedDocumentResponse> GenerateAsync(
        QueueReportResponse report,
        CancellationToken cancellationToken)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Tanggal,Kode Prodi,Program Studi,Total Tiket,Selesai,Dilewati/Batal,Rata-rata Durasi (Menit)");

        foreach (var row in report.DailyRows)
        {
            var safeName = row.DepartmentName.Replace("\"", "\"\"");
            sb.AppendLine($"{row.Date:yyyy-MM-dd},{row.DepartmentCode},\"{safeName}\",{row.TotalTickets},{row.CompletedCount},{row.SkippedOrCancelledCount},{row.AverageServiceMinutes:0.0}");
        }

        var bom = Encoding.UTF8.GetPreamble();
        var body = Encoding.UTF8.GetBytes(sb.ToString());
        var stream = new MemoryStream(bom.Length + body.Length);
        stream.Write(bom, 0, bom.Length);
        stream.Write(body, 0, body.Length);
        stream.Position = 0;

        var fileName = $"rekap-antrean-{report.DepartmentFilter.ToLowerInvariant()}-{DateTime.Now:yyyyMMdd}.csv";

        return Task.FromResult(new GeneratedDocumentResponse
        {
            Content = stream,
            FileName = fileName,
            ContentType = "text/csv; charset=utf-8"
        });
    }
}
