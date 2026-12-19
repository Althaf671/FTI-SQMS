using FTI.SQMS.Web.Infrastructures.Storage;
using FTI.SQMS.Web.SharedKernel.Constants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FTI.SQMS.Web.Infrastructures.Persistance.Configurations;

internal sealed class PendingFileDeletionConfiguration : IEntityTypeConfiguration<PendingFileDeletion>
{
    public void Configure(EntityTypeBuilder<PendingFileDeletion> builder)
    {
        builder.ToTable("pending_file_deletion");
        builder.HasKey(x => x.Id);

        builder.HasIndex(x => x.ScheduledDeleteAt);
        builder.HasIndex(x => x.PublicId);

        builder.Property(x => x.Id)
            .HasColumnName("pending_file_deletion_id")
            .HasMaxLength(EntityConstant.UlidAbsoluteLength)
            .ValueGeneratedNever();

        builder.Property(x => x.PublicId)
            .HasColumnName("public_id")
            .HasMaxLength(FileMetadataConstant.MaxPublicIdLength)
            .IsRequired();

        builder.Property(x => x.MarkedAt)
            .HasColumnName("marked_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.Property(x => x.ScheduledDeleteAt)
            .HasColumnName("scheduled_delete_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.Property(x => x.RetryCount)
            .HasColumnName("retry_count")
            .HasDefaultValue(0)
            .IsRequired();

        builder.Property(x => x.LastError)
            .HasColumnName("last_error")
            .HasMaxLength(500)
            .IsRequired(false);
    }
}
