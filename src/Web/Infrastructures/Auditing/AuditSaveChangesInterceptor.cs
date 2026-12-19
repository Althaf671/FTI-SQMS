

using System.Text.Json;
using FTI.SQMS.Web.SharedKernel.Abstractions;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace FTI.SQMS.Web.Infrastructures.Auditing;

internal sealed class AuditSaveChangesInterceptor : SaveChangesInterceptor
{
    private const int MaxValueLength = 200;

    private static readonly HashSet<string> IgnoredProperties =
    [
        nameof(EntityBase.CreatedAt),
        nameof(EntityBase.UpdatedAt),
        nameof(EntityBase.DeletedAt),
        nameof(EntityBase.IsDeleted)
    ];

    private readonly IUserContext _userContext;

    public AuditSaveChangesInterceptor(IUserContext userContext)
    {
        _userContext = userContext;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (eventData.Context is not null)
            CaptureAuditLogs(eventData.Context);

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void CaptureAuditLogs(DbContext context)
    {
        var entries = context.ChangeTracker
            .Entries<EntityBase>()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .ToList();

        if (entries.Count == 0)
            return;

        var actorUserId = string.IsNullOrWhiteSpace(_userContext.UserId)
            ? "system"
            : _userContext.UserId;

        var ipAddress = _userContext.IpAddress;
        var logs = new List<AuditLog>(entries.Count);

        foreach (var entry in entries)
        {
            var entityType = entry.Entity.GetType().Name;
            var entityId = entry.Entity.Id;

            if (entry.State == EntityState.Added)
            {
                logs.Add(AuditLog.Create(
                    actorUserId: actorUserId,
                    action: $"{entityType}.Created",
                    entityType: entityType,
                    entityId: entityId,
                    ipAddress: ipAddress));
                continue;
            }

            if (entry.State == EntityState.Deleted)
            {
                logs.Add(AuditLog.Create(
                    actorUserId: actorUserId,
                    action: $"{entityType}.HardDeleted",
                    entityType: entityType,
                    entityId: entityId,
                    ipAddress: ipAddress));
                continue;
            }

            var isDeletedProp = entry.Property(nameof(EntityBase.IsDeleted));
            if (isDeletedProp.IsModified
                && isDeletedProp.OriginalValue is false
                && isDeletedProp.CurrentValue is true)
            {
                logs.Add(AuditLog.Create(
                    actorUserId: actorUserId,
                    action: $"{entityType}.Deleted",
                    entityType: entityType,
                    entityId: entityId,
                    ipAddress: ipAddress));
                continue;
            }

            var prevValues = new Dictionary<string, string?>();
            var newValues = new Dictionary<string, string?>();

            foreach (var prop in entry.Properties)
            {
                var name = prop.Metadata.Name;
                if (!prop.IsModified || IgnoredProperties.Contains(name))
                    continue;

                if (Equals(prop.OriginalValue, prop.CurrentValue))
                    continue;

                prevValues[name] = FormatValue(prop.OriginalValue);
                newValues[name] = FormatValue(prop.CurrentValue);
            }

            if (newValues.Count == 0)
                continue;

            logs.Add(AuditLog.Create(
                actorUserId: actorUserId,
                action: $"{entityType}.Updated",
                entityType: entityType,
                entityId: entityId,
                ipAddress: ipAddress,
                previousValues: JsonSerializer.Serialize(prevValues),
                newValues: JsonSerializer.Serialize(newValues)));
        }

        if (logs.Count > 0)
            context.Set<AuditLog>().AddRange(logs);
    }

    private static string? FormatValue(object? value)
    {
        if (value is null)
            return null;

        var text = value.ToString();
        if (text is null || text.Length <= MaxValueLength)
            return text;

        return string.Concat(text.AsSpan(0, MaxValueLength), "...");
    }
}
