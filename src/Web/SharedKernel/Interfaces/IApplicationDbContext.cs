using System.Data.Common;
using FTI.SQMS.Web.Infrastructures.Auditing;
using FTI.SQMS.Web.Infrastructures.FeatureFlags;
using FTI.SQMS.Web.Infrastructures.Identity;
using FTI.SQMS.Web.Infrastructures.Outbox;
using FTI.SQMS.Web.Infrastructures.Storage;
using FTI.SQMS.Web.Modules.Departments.Domain;
using FTI.SQMS.Web.Modules.Devices.Domain;
using FTI.SQMS.Web.Modules.Queues.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace FTI.SQMS.Web.SharedKernel.Interfaces;

public interface IApplicationDbContext
{
    internal DbSet<ApplicationUser> ApplicationUsers { get; }
    internal DbSet<IdentityUserRole<string>> UserRoles { get; }
    internal DbSet<IdentityRole> Roles { get; }
    internal DbSet<OutboxMessage> OutboxMessages { get; }
    internal DbSet<AuditLog> AuditLogs { get; }
    internal DbSet<UserSession> UserSessions { get; }
    internal DbSet<FeatureFlag> FeatureFlags { get; }
    internal DbSet<PendingFileDeletion> PendingFileDeletions { get; }

    internal DbSet<Department> Departments { get; }
    internal DbSet<ServiceDesk> ServiceDesks { get; }
    internal DbSet<KioskDevice> KioskDevices { get; }
    internal DbSet<QueueSession> QueueSessions { get; }
    internal DbSet<QueueTicket> QueueTickets { get; }

    public Task<int> SaveChangesAsync(
        CancellationToken cancellationToken);

    public Task<IDbContextTransaction> BeginTransactionAsync(
        CancellationToken ct);

    public DbConnection GetDbConnection();
}