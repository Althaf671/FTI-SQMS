using System.Data.Common;
using System.Linq.Expressions;
using System.Reflection;
using FTI.SQMS.Web.Infrastructures.Auditing;
using FTI.SQMS.Web.Infrastructures.FeatureFlags;
using FTI.SQMS.Web.Infrastructures.Identity;
using FTI.SQMS.Web.Infrastructures.Outbox;
using FTI.SQMS.Web.Infrastructures.Storage;
using FTI.SQMS.Web.Modules.Departments.Domain;
using FTI.SQMS.Web.Modules.Devices.Domain;
using FTI.SQMS.Web.Modules.Queues.Domain;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace FTI.SQMS.Web.Infrastructures.Persistance;

internal sealed class ApplicationDbContext :
    IdentityDbContext<ApplicationUser>, IApplicationDbContext
{
    public DbSet<ApplicationUser> ApplicationUsers => Set<ApplicationUser>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();
    public DbSet<FeatureFlag> FeatureFlags => Set<FeatureFlag>();
    public DbSet<PendingFileDeletion> PendingFileDeletions => Set<PendingFileDeletion>();

    public DbSet<Department> Departments => Set<Department>();
    public DbSet<ServiceDesk> ServiceDesks => Set<ServiceDesk>();
    public DbSet<KioskDevice> KioskDevices => Set<KioskDevice>();
    public DbSet<QueueSession> QueueSessions => Set<QueueSession>();
    public DbSet<QueueTicket> QueueTickets => Set<QueueTicket>();

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());

        foreach (var entityType in builder.Model.GetEntityTypes())
        {
            if (typeof(IDeletable).IsAssignableFrom(entityType.ClrType))
            {
                var parameter = Expression.Parameter(entityType.ClrType, "e");
                var property = Expression.Property(parameter, nameof(IDeletable.IsDeleted));
                var condition = Expression.Equal(property, Expression.Constant(false));
                var lambda = Expression.Lambda(condition, parameter);

                builder.Entity(entityType.ClrType).HasQueryFilter(lambda);
            }
        }
    }

    public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken ct)
    {
        return Database.BeginTransactionAsync(ct);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.Entity is IDeletable && entry.State == EntityState.Deleted)
            {
                entry.State = EntityState.Modified;
                entry.Property(nameof(IDeletable.IsDeleted)).CurrentValue = true;
                entry.Property(nameof(IDeletable.DeletedAt)).CurrentValue = DateTimeOffset.UtcNow;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }

    public DbConnection GetDbConnection()
        => Database.GetDbConnection();
}