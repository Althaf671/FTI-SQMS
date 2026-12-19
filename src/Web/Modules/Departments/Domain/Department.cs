using FTI.SQMS.Web.SharedKernel.Abstractions;
using FTI.SQMS.Web.SharedKernel.Extensions;

namespace FTI.SQMS.Web.Modules.Departments.Domain;

internal sealed class Department : EntityBase
{
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? TicketPrefix { get; private set; }
    public bool IsActive { get; private set; }

    private Department() { }

    private Department(
        string id,
        string name,
        string code,
        string? ticketPrefix,
        bool isActive) : base(id)
    {
        Name = name;
        Code = code;
        TicketPrefix = ticketPrefix;
        IsActive = isActive;
    }

    public static Result<Department> Create(
        string name, 
        string code,
        string? ticketPrefix)
    {
        var validated = Validate();
        if (validated.IsFailure)
            return Result<Department>.Failure(validated.Error);

        code = code.Trim().ToUpperInvariant();
        ticketPrefix = string.IsNullOrWhiteSpace(ticketPrefix)
            ? code
            : ticketPrefix.Trim().ToUpperInvariant();

        return Result<Department>.Success(
            new Department(
                id: Ulid.NewUlid().ToString(),
                name: name.Trim().ToPascalCaseWithSpaces(),
                code: code,
                ticketPrefix: ticketPrefix,
                isActive: true));
    }

    public Result Rename(string name)
    {
        name = name.Trim().ToPascalCaseWithSpaces();

        if (string.Equals(Name, name))
            return Result.Idempotance;

        Name = name;

        MarkAsUpdated();

        return Result.Success;
    }

    public Result ChangeTicketPrefix(string? ticketPrefix)
    {
        ticketPrefix = ticketPrefix?.Trim().ToUpperInvariant();

        if (string.Equals(TicketPrefix, ticketPrefix))
            return Result.Idempotance;

        TicketPrefix = ticketPrefix;

        MarkAsUpdated();

        return Result.Success;
    }

    public Result Activate()
    {
        if (IsActive)
            return Result.Idempotance;

        IsActive = true;

        MarkAsUpdated();

        return Result.Success;
    }

    public Result Deactivate()
    {
        if (!IsActive)
            return Result.Idempotance;

        IsActive = false;

        MarkAsUpdated();

        return Result.Success;
    }

    private static Result Validate()
    {
        return Result.Success;
    }
}