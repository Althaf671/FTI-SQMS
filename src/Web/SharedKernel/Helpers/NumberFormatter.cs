

using System.ComponentModel;
using System.Globalization;
using FTI.SQMS.Web.SharedKernel.Constants;
using FTI.SQMS.Web.SharedKernel.Enums;

namespace FTI.SQMS.Web.SharedKernel.Helpers;

public static class NumberFormatter
{
    private static readonly CultureInfo Id = CultureInfo.GetCultureInfo("id-ID");

    // 1500000 -> "Rp 1.500.000"
    public static string Rupiah(decimal value) =>
        $"Rp {value.ToString("N0", Id)}";

    public static string ToFormattedMoney(Currency currency, decimal value) =>
        $"{ToCurrencySymbol(currency)} {value.ToString("N0", SelectedCulture(currency))}";

    public static string ToCurrencySymbol(Currency currency) =>
        currency switch
        {
            Currency.IDR => "Rp",
            Currency.USD => "$",
            Currency.EUR => "€",
            _ => throw new InvalidEnumArgumentException("Mata uang yang dipilih tidak valid.")
        };

    public static CultureInfo SelectedCulture(Currency currency) =>
        currency switch
        {
            Currency.IDR => CultureInfo.GetCultureInfo("id-ID"),
            Currency.USD => CultureInfo.GetCultureInfo("en-US"),
            Currency.EUR => CultureInfo.GetCultureInfo("fr-FR"),
            _ => throw new InvalidEnumArgumentException("Mata uang yang dipilih tidak valid.")
        };

    public static string Rupiah(decimal? value) =>
        value.HasValue ? Rupiah(value.Value) : "-";

    public static string RupiahCompact(decimal value)
    {
        var abs = Math.Abs(value);

        if (abs >= 1_000_000_000m) return $"Rp {Trim(value / 1_000_000_000m)} Milliar";
        if (abs >= 100_000_000m) return $"Rp {Trim(value / 1_000_000m)} Juta";

        return Rupiah(value);
    }

    public static string RupiahCompact(decimal? value) =>
        value.HasValue ? RupiahCompact(value.Value) : "-";

    // maksimal 2 desimal, nol di belakang dibuang: 7.5 -> "7,5", 250 -> "250"
    private static string Trim(decimal value) =>
        value.ToString("0.##", Id);

    // 90 -> "90 menit"
    public static string Minutes(int value) =>
        $"{value.ToString("N0", Id)} menit";

    public static string Minutes(int? value) =>
        value.HasValue ? Minutes(value.Value) : "-";

    // 1500000 -> "1.500.000"
    public static string Number(decimal value) =>
        value.ToString("N0", Id);

    // "Rp 1.500.000" / "90 menit" 
    public static bool TryParseDigits(string? input, out long result)
    {
        var digits = new string((input ?? string.Empty).Where(char.IsDigit).ToArray());
        return long.TryParse(digits, out result);
    }

    public static string GetUniqueTimestamp(DateTimeOffset now) =>
        $"{now.ToString(FileStorageConstant.TimestampFormat)}_{Guid.NewGuid():N}";
}