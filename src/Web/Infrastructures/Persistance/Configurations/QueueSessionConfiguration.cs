using FTI.SQMS.Web.Modules.Departments.Domain;
using FTI.SQMS.Web.Modules.Queues.Domain;
using FTI.SQMS.Web.SharedKernel.Constants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FTI.SQMS.Web.Infrastructures.Persistance.Configurations;

internal sealed class QueueSessionConfiguration : IEntityTypeConfiguration<QueueSession>
{
    public void Configure(EntityTypeBuilder<QueueSession> builder)
    {
        builder.ToTable("queue_session");
        builder.HasKey(x => x.Id);

        builder.HasIndex(x => new { x.DepartmentId, x.ServiceDate })
            .IsUnique();

        builder.HasIndex(x => x.SessionStatus);

        builder.Property(x => x.Id)
            .HasColumnName("queue_session_id")
            .HasMaxLength(EntityConstant.UlidAbsoluteLength)
            .ValueGeneratedNever();

        builder.Property(x => x.DepartmentId)
            .HasColumnName("department_id")
            .HasMaxLength(EntityConstant.UlidAbsoluteLength)
            .IsRequired();

        builder.Property(x => x.ServiceDate)
            .HasColumnName("service_date")
            .HasColumnType("date")
            .IsRequired();

        builder.Property(x => x.LastSequenceNumber)
            .HasColumnName("last_sequence_number")
            .HasDefaultValue(0)
            .IsRequired();

        builder.Property(x => x.SessionStatus)
            .HasColumnName("session_status")
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(x => x.OpenedAt)
            .HasColumnName("opened_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.Property(x => x.ClosedAt)
            .HasColumnName("closed_at")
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

        builder.HasOne<Department>()
            .WithMany()
            .HasForeignKey(x => x.DepartmentId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.Ignore(x => x.DomainEvents);
    }
}
