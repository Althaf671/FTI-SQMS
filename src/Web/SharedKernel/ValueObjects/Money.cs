

using FTI.SQMS.Web.SharedKernel.Abstractions;
using FTI.SQMS.Web.SharedKernel.Constants;
using FTI.SQMS.Web.SharedKernel.Enums;
using FTI.SQMS.Web.SharedKernel.Errors;

namespace FTI.SQMS.Web.SharedKernel.ValueObjects;

/// <summary>
/// Value Object yang merepresentasikan nilai uang beserta mata uangnya secara immutable.
/// </summary>
public sealed class Money : ValueObjectBase
{
    /// <summary>Nominal jumlah uang.</summary>
    public decimal Amount { get; private set; }

    /// <summary>Mata uang yang digunakan.</summary>
    public Currency Currency { get; private set; }

    private Money() { }

    private Money(decimal amount, Currency currency)
    {
        Amount = amount;
        Currency = currency;
    }

    public static Result<Money> Create(decimal amount, Currency currency)
    {
        var validated = Validate(amount);
        if (validated.IsFailure)
            return Result<Money>.Failure(validated.Error);

        return Result<Money>.Success(new Money(amount, currency));
    }

    private static Result Validate(decimal amount)
    {
        if (amount is < MoneyConstant.MinAmount)
            return Result.Failure(MoneyError.AmountTooLow);

        if (amount is > MoneyConstant.MaxAmount)
            return Result.Failure(MoneyError.AmountExceedLimit);

        return Result.Success;
    }

    public override IEnumerable<object> GetAtomicValue()
    {
        yield return Amount;
        yield return Currency;
    }

    public Result<Money> Add(Money other)
    {
        if (other is null)
            return Result<Money>.Failure(MoneyError.CurrencyMismatch);

        if (Currency != other.Currency)
            return Result<Money>.Failure(MoneyError.CurrencyMismatch);

        return Create(Amount + other.Amount, Currency);
    }

    public Result<Money> Multiply(int multiplier)
    {
        if (multiplier <= 0)
            return Result<Money>.Failure(MoneyError.InvalidMultiplier);

        return Create(Amount * multiplier, Currency);
    }
}