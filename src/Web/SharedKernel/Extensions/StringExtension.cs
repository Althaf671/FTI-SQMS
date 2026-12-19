

using System.Globalization;
using System.Text.RegularExpressions;

namespace FTI.SQMS.Web.SharedKernel.Extensions;


public static partial class StringExtensions
{
    [GeneratedRegex("([a-z])([A-Z])")]
    private static partial Regex ProblemTitleRegex();

    [GeneratedRegex("(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])")]
    private static partial Regex SeparateRegex();

    [GeneratedRegex(@"(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])")]
    private static partial Regex WordBoundaryRegex();

    [GeneratedRegex(@"[^a-zA-Z0-9]+")]
    private static partial Regex NonAlphanumericRegex();

    private static readonly Regex WordBoundary = WordBoundaryRegex();

    public static string ToProblemTitle(this string code)
    {
        var cleanCode = code.Contains('.')
            ? code.Split('.').Last()
            : code;

        return ProblemTitleRegex().Replace(cleanCode, "$1 $2");
    }

    public static string SeparateWord(this string word)
        => word.ToProblemTitle();

    public static string ToPascalCase(this string word)
        => string.Concat(
            word.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(word => char.ToUpperInvariant(word[0]) + word[1..]));

    public static string ToPascalCaseWithSpaces(this string word)
        => string.Join(
            ' ',
            WordBoundary.Replace(word, " ")
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(x => char.ToUpperInvariant(x[0]) + x[1..]));

    public static string ToKebabCase(this string word)
    {
        if (string.IsNullOrEmpty(word))
            return string.Empty;

        var withSeparators = SeparateRegex().Replace(word, "-");

        return withSeparators.ToLowerInvariant();
    }

    public static string Digits(this string word)
        => string.Concat(word.Where(char.IsDigit));

    public static string Ellipsis(this string value, int maxLength)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        if (maxLength <= 0)
            return "...";

        if (value.Length <= maxLength)
            return value;

        return value[..maxLength].TrimEnd() + "...";
    }

    public static string ToSlug(this string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        return NonAlphanumericRegex()
            .Replace(value.Trim().ToLowerInvariant(), "-")
            .Trim('-');
    }

    /// <summary>
    /// Spesifik untuk parse kode url.
    /// </summary>
    public static bool TryParseCode(
        this string code,
        string prefix,
        out DateTime date,
        out int number)
    {
        date = default;
        number = 0;

        var parts = code.Split('-', 3);

        return parts.Length == 3
            && parts[0] == prefix.ToUpperInvariant()
            && DateTime.TryParseExact(
                parts[1], "yyyyMMdd", CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out date)
            && int.TryParse(
                parts[2], NumberStyles.None, CultureInfo.InvariantCulture,
                out number);
    }
}