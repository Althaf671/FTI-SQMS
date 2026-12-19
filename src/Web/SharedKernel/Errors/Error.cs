

using FTI.SQMS.Web.SharedKernel.Enums;

namespace FTI.SQMS.Web.SharedKernel.Errors;

public sealed record Error
{
    public static readonly Error None = new(ErrorType.None, string.Empty, null, null);

    public ErrorType ErrorType { get; init; }
    public string Code { get; init; }
    public string? Description { get; init; } = null;
    public string? Domain { get; init; } = null;
    public string? Field { get; init; }

    private Error(ErrorType errorType, string code, string? description, string? domain)
    {
        ErrorType = errorType;
        Code = code;
        Description = description;
        Domain = domain;
    }

    public static Error Create(
        ErrorType errorType,
        string code,
        string description,
        string domain)
    {
        return new(errorType, $"{domain}Errors.{code}", description, domain);
    }

    public override string ToString()
    {
        return
        $"""
        Error:
            ErrorType = {ErrorType};
            Code = {Code};
            Description = {Description};
            Domain = {Domain};
        """;
    }
}