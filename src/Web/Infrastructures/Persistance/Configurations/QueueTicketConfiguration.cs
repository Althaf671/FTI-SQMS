using FTI.SQMS.Web.Infrastructures.Identity;
using FTI.SQMS.Web.Modules.Departments.Domain;
using FTI.SQMS.Web.Modules.Devices.Domain;
using FTI.SQMS.Web.Modules.Queues.Domain;
using FTI.SQMS.Web.SharedKernel.Constants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FTI.SQMS.Web.Infrastructures.Persistance.Configurations;

internal sealed class QueueTicketConfiguration : IEntityTypeConfiguration<QueueTicket>
{
    public void Configure(EntityTypeBuilder<QueueTicket> builder)
    {
        builder.ToTable("queue_ticket");
        builder.HasKey(x => x.Id);

        builder.HasIndex(x => new { x.QueueSessionId, x.SequenceNumber })
            .IsUnique();

        builder.HasIndex(x => x.DepartmentId);
        builder.HasIndex(x => x.TicketStatus);
        builder.HasIndex(x => x.IssuedAt);

        builder.Property(x => x.Id)
            .HasColumnName("queue_ticket_id")
            .HasMaxLength(EntityConstant.UlidAbsoluteLength)
            .ValueGeneratedNever();

        builder.Property(x => x.QueueSessionId)
            .HasColumnName("queue_session_id")
            .HasMaxLength(EntityConstant.UlidAbsoluteLength)
            .IsRequired();

        builder.Property(x => x.DepartmentId)
            .HasColumnName("department_id")
            .HasMaxLength(EntityConstant.UlidAbsoluteLength)
            .IsRequired();

        builder.Property(x => x.ServiceDeskId)
            .HasColumnName("service_desk_id")
            .HasMaxLength(EntityConstant.UlidAbsoluteLength)
            .IsRequired(false);

        builder.Property(x => x.KioskDeviceId)
            .HasColumnName("kiosk_device_id")
            .HasMaxLength(EntityConstant.UlidAbsoluteLength)
            .IsRequired(false);

        builder.Property(x => x.CalledByUserId)
            .HasColumnName("called_by_user_id")
            .HasMaxLength(450)
            .IsRequired(false);

        builder.Property(x => x.TicketNumber)
            .HasColumnName("ticket_number")
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(x => x.SequenceNumber)
            .HasColumnName("sequence_number")
            .IsRequired();

        builder.Property(x => x.ServiceCategory)
            .HasColumnName("service_category")
            .HasMaxLength(100)
            .IsRequired(false);

        builder.Property(x => x.TicketStatus)
            .HasColumnName("ticket_status")
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(x => x.SourceChannel)
            .HasColumnName("source_channel")
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(x => x.EstimatedWaitMinutes)
            .HasColumnName("estimated_wait_minutes")
            .IsRequired(false);

        builder.Property(x => x.RecallCount)
            .HasColumnName("recall_count")
            .HasDefaultValue(0)
            .IsRequired();

        builder.Property(x => x.IssuedAt)
            .HasColumnName("issued_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.Property(x => x.CalledAt)
            .HasColumnName("called_at")
            .HasColumnType("timestamptz")
            .IsRequired(false);

        builder.Property(x => x.StartedAt)
            .HasColumnName("started_at")
            .HasColumnType("timestamptz")
            .IsRequired(false);

        builder.Property(x => x.CompletedAt)
            .HasColumnName("completed_at")
            .HasColumnType("timestamptz")
            .IsRequired(false);

        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamptz")
            .IsRequired(false);

        builder.Property(x => x.IsDeleted)
            .HasColumnName("is_deleted")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(x => x.DeletedAt)
            .HasColumnName("deleted_at")
            .HasColumnType("timestamptz")
            .IsRequired(false);

        builder.Property(x => x.RowVersion)
            .HasColumnName("xmin")
            .HasColumnType("xid")
            .ValueGeneratedOnAddOrUpdate()
            .IsConcurrencyToken();

        builder.HasOne<QueueSession>()
            .WithMany()
            .HasForeignKey(x => x.QueueSessionId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Department>()
            .WithMany()
            .HasForeignKey(x => x.DepartmentId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ServiceDesk>()
            .WithMany()
            .HasForeignKey(x => x.ServiceDeskId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne<KioskDevice>()
            .WithMany()
            .HasForeignKey(x => x.KioskDeviceId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.CalledByUserId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Ignore(x => x.DomainEvents);
    }
}
