

namespace FTI.SQMS.Web.SharedKernel.Extensions;

public static class PhoneNumberExtensions
{
    // 0878... / 878... / 62878... / +62878... -> +62878...
    public static string ToIndonesianPhoneNumber(this string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        string digits = new(value.Where(char.IsDigit).ToArray());

        if (digits.StartsWith("62"))
            digits = digits[2..];
        else if (digits.StartsWith("0"))
            digits = digits[1..];

        if (digits.Length == 0)
            return string.Empty;

        return "+62" + digits;
    }

    // +62878... -> 62878...
    public static string ToWhatsAppNumber(this string? value)
    {
        return value.ToIndonesianPhoneNumber()
            .Replace("+", string.Empty);
    }

    // 0878... -> +62 878-1234-5678
    public static string FormatIndonesianPhoneNumber(this string? value)
    {
        string normalized = value.ToIndonesianPhoneNumber();

        if (normalized.Length < 12 || normalized.Length > 15)
            return normalized;

        string digits = normalized[3..];

        if (!digits.StartsWith('8'))
            return normalized;

        var parts = new List<string> { digits[..3] };

        for (int i = 3; i < digits.Length; i += 4)
        {
            parts.Add(digits[i..Math.Min(i + 4, digits.Length)]);
        }

        return "+62 " + string.Join("-", parts);
    }

    // Validasi nomor HP Indonesia
    public static bool IsValidIndonesianPhoneNumber(this string? value)
    {
        string normalized = value.ToIndonesianPhoneNumber();

        if (normalized.Length < 12 || normalized.Length > 15)
            return false;

        return normalized.StartsWith("+628");
    }
}