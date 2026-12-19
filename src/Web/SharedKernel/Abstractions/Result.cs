

using FTI.SQMS.Web.SharedKernel.Errors;

namespace FTI.SQMS.Web.SharedKernel.Abstractions;

public class Result
{
    protected Result(
        bool isSuccess,
        bool isIdempotent,
        IReadOnlyList<Error> errors)
    {
        if (isSuccess && errors.Count > 0 ||
            !isSuccess && errors.Count == 0 ||
            !isSuccess && errors.Any(e => e == Error.None))
        {
            throw new ArgumentException("Invalid error", nameof(errors));
        }

        IsIdempotent = isIdempotent;
        IsSuccess = isSuccess;
        Errors = errors;
    }

    public bool IsIdempotent { get; }

    public bool IsSuccess { get; }

    public bool IsFailure => !IsSuccess;

    public IReadOnlyList<Error> Errors { get; }

    public Error Error => Errors.Count > 0 ? Errors[0] : Error.None;

    public static Result Success => new(true, false, []);

    public static Result Idempotance => new(true, true, []);

    public bool IsChanged => IsSuccess && !IsIdempotent;

    public static Result Failure(Error error) => new(false, false, [error]);

    public static Result Failure(IEnumerable<Error> errors) => new(false, false, errors.ToList());

    public Result Bind(Func<Result> next)
    {
        if (IsFailure)
            return this;

        var nextResult = next();
        if (nextResult.IsFailure)
            return nextResult;

        return IsChanged || nextResult.IsChanged
            ? Success
            : Idempotance;
    }

    public Result BindIf(bool condition, Func<Result> next) =>
        condition ? Bind(next) : this;
}

public class Result<T> : Result
{
    public T? Value { get; }

    private Result(T? value, bool isSuccess, bool isIdempotent, IReadOnlyList<Error> errors)
        : base(isSuccess, isIdempotent, errors)
    {
        Value = value;
    }

    public static new Result<T> Idempotance(T value) =>
        new(value, true, true, []);

    public static new Result<T> Success(T value) =>
        new(value, true, false, []);

    public static new Result<T> Failure(Error error) =>
        new(default, false, false, [error]);

    public static new Result<T> Failure(IEnumerable<Error> errors) =>
        new(default, false, false, errors.ToList());
}