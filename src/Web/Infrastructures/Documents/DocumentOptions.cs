

using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace FTI.SQMS.Web.Infrastructures.Documents;

internal sealed class DocumentOptions
{
    public const string SectionName = "Documents";

    [ValidateObjectMembers]
    public PdfSettings Pdf { get; set; } = new();

    [ValidateObjectMembers]
    public CsvSettings Csv { get; set; } = new();

    public sealed class PdfSettings
    {
        [Required(ErrorMessage = "Documents:Pdf:PageSize wajib diisi.")]
        public string PageSize { get; set; } = "A4";

        [Required(ErrorMessage = "Documents:Pdf:Orientation wajib diisi.")]
        public string Orientation { get; set; } = "Portrait";

        [Required(ErrorMessage = "Documents:Pdf:DefaultFontFamily wajib diisi.")]
        public string DefaultFontFamily { get; set; } = "Arial";

        public int DefaultFontSize { get; set; } = 10;

        [Required(ErrorMessage = "Documents:Pdf:DateFormat wajib diisi.")]
        public string DateFormat { get; set; } = "dd MMM yyyy";
    }

    public sealed class CsvSettings
    {
        [Required(ErrorMessage = "Documents:Csv:Delimiter wajib diisi.")]
        public string Delimiter { get; set; } = ",";

        public bool HasHeaderRecord { get; set; } = true;
        public bool TrimFields { get; set; } = true;

        [Required(ErrorMessage = "Documents:Csv:DateFormat wajib diisi.")]
        public string DateFormat { get; set; } = "yyyy-MM-dd";

        public bool LeaveOpen { get; set; }
    }
}