using FTI.SQMS.Web.Infrastructures.Auditing;
using FTI.SQMS.Web.SharedKernel.Constants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FTI.SQMS.Web.Infrastructures.Persistance.Configurations;

internal sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("audit_log");
        builder.HasKey(x => x.Id);

        builder.HasIndex(x => x.OccurredOn);
        builder.HasIndex(x => new { x.ActorUserId, x.OccurredOn });
        builder.HasIndex(x => new { x.EntityType, x.EntityId });

        builder.Property(x => x.Id)
            .HasColumnName("audit_log_id")
            .HasMaxLength(EntityConstant.UlidAbsoluteLength)
            .ValueGeneratedNever();

        builder.Property(x => x.ActorUserId)
            .HasColumnName("actor_user_id")
            .HasMaxLength(450)
            .IsRequired();

        builder.Property(x => x.Action)
            .HasColumnName("action")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.EntityType)
            .HasColumnName("entity_type")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.EntityId)
            .HasColumnName("entity_id")
            .HasMaxLength(EntityConstant.UlidAbsoluteLength)
            .IsRequired(false);

        builder.Property(x => x.Description)
            .HasColumnName("description")
            .HasMaxLength(1000)
            .IsRequired(false);

        builder.Property(x => x.PreviousValues)
            .HasColumnName("previous_values")
            .HasColumnType("jsonb")
            .IsRequired(false);

        builder.Property(x => x.NewValues)
            .HasColumnName("new_values")
            .HasColumnType("jsonb")
            .IsRequired(false);

        builder.Property(x => x.IpAddress)
            .HasColumnName("ip_address")
            .HasColumnType("inet")
            .IsRequired(false);

        builder.Property(x => x.OccurredOn)
            .HasColumnName("occurred_on")
            .HasColumnType("timestamptz")
            .IsRequired();
    }
}