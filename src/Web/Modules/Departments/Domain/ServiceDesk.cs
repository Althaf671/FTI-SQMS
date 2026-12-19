using FTI.SQMS.Web.Modules.Departments.Common.Enums;
using FTI.SQMS.Web.Modules.Departments.Common.Errors;
using FTI.SQMS.Web.SharedKernel.Abstractions;
using FTI.SQMS.Web.SharedKernel.Extensions;

namespace FTI.SQMS.Web.Modules.Departments.Domain;

internal sealed class ServiceDesk : EntityBase
{
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public ServiceDeskStatus DeskStatus { get; private set; }
    public string? AssignedAdminUserId { get; private set; } 
    public string DepartmentId { get; private set; } = string.Empty;

    private ServiceDesk() { }

    private ServiceDesk(
        string id,
        string code,
        string name,
        ServiceDeskStatus deskStatus,
        string? assignedAdminUserId,
        string departmentId) : base(id)
    {
        Code = code;
        Name = name;
        DeskStatus = deskStatus;
        AssignedAdminUserId = assignedAdminUserId;
        DepartmentId = departmentId;
    }   

    public static Result<ServiceDesk> Create(
        string code,
        string name,
        string? assignedAdminUserId,
        string departmentId)
    {
        var validated = Validate();
        if (validated.IsFailure)
            return Result<ServiceDesk>.Failure(validated.Error);

        return Result<ServiceDesk>.Success(
            new ServiceDesk(
                id: Ulid.NewUlid().ToString(),
                code: code.Trim().ToUpperInvariant(),
                name: name.Trim().ToPascalCaseWithSpaces(),
                deskStatus: ServiceDeskStatus.Closed,
                assignedAdminUserId: assignedAdminUserId,
                departmentId: departmentId));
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

    public Result AssignAdmin(string? appUserId)
    {      
        if (string.Equals(AssignedAdminUserId, appUserId))
            return Result.Idempotance;

        AssignedAdminUserId = appUserId;

        MarkAsUpdated();

        return Result.Success;
    }

    public Result Open(string? appUserId)
    {
        appUserId = string.IsNullOrWhiteSpace(appUserId)
            ? AssignedAdminUserId
            : appUserId;

        if (DeskStatus == ServiceDeskStatus.Open)
            return Result.Idempotance;

        DeskStatus = ServiceDeskStatus.Open;
        AssignedAdminUserId = appUserId;

        MarkAsUpdated();

        return Result.Success;
    }

    public Result Pause()
    {
        var editable = EnsureEditable();
        if (editable.IsFailure)
            return Result.Failure(editable.Error);

        if (DeskStatus == ServiceDeskStatus.Paused)
            return Result.Idempotance;

        DeskStatus = ServiceDeskStatus.Paused;
        
        MarkAsUpdated();

        return Result.Success;
    }

    public Result Close()
    {
        if (DeskStatus == ServiceDeskStatus.Closed)
            return Result.Idempotance;

        DeskStatus = ServiceDeskStatus.Closed;

        MarkAsUpdated();

        return Result.Success;
    }

    private static Result Validate()
    {
        return Result.Success;
    }

    private Result EnsureEditable()
    {
        if (DeskStatus == ServiceDeskStatus.Closed)
            return Result.Failure(ServiceDeskErrors.CantEditWhenClosed);

        return Result.Success;
    }
}