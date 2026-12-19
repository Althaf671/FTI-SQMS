

using FTI.SQMS.Web.SharedKernel.Constants;
using FTI.SQMS.Web.SharedKernel.Enums;
using FTI.SQMS.Web.SharedKernel.ValueObjects;

namespace FTI.SQMS.Web.SharedKernel.Errors;

internal static class MoneyError
{
    private const string DOMAIN = nameof(Money);

    public static readonly Error AmountTooLow =
        Error.Create(
            ErrorType.BadRequest,
            $"{DOMAIN}.AmountTooLow",
            $"Nominal yang dimasukan terlalu kecil, batas minimal adalah Rp.{MoneyConstant.MinAmount:N0} (seratus Rupiah).",
            DOMAIN);

    public static readonly Error AmountExceedLimit =
        Error.Create(
            ErrorType.BadRequest,
            $"{DOMAIN}.AmountExceedLimit",
            $"Nominal yang dimasukan terlalu besar, batas maksimal adalah Rp.{MoneyConstant.MaxAmount:N0} (satu triliun Rupiah).",
            DOMAIN);

    public static readonly Error CurrencyRequired =
        Error.Create(
            ErrorType.BadRequest,
            $"{DOMAIN}.CurrencyRequired",
            "Mata uang tidak boleh kosong.",
            DOMAIN);

    public static readonly Error CurrencyMismatch =
        Error.Create(
            ErrorType.BadRequest,
            $"{DOMAIN}.CurrencyMismatch",
            "Mata uang harus sama untuk melakukan operasi penjumlahan.",
            DOMAIN);

    public static readonly Error InvalidMultiplier =
        Error.Create(
            ErrorType.BadRequest,
            $"{DOMAIN}.InvalidMultiplier",
            "Pengali harus lebih besar dari nol.",
            DOMAIN);
}