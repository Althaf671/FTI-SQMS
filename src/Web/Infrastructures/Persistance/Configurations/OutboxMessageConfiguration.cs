using FTI.SQMS.Web.Infrastructures.Outbox;
using FTI.SQMS.Web.SharedKernel.Constants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FTI.SQMS.Web.Infrastructures.Persistance.Configurations;

internal sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("outbox_message");
        builder.HasKey(x => x.Id);

        builder.HasIndex(x => x.OccurredOn)
            .HasFilter("\"processed_at\" IS NULL");

        builder.HasIndex(x => x.ProcessedAt);

        builder.Property(x => x.Id)
            .HasColumnName("outbox_message_id")
            .HasMaxLength(EntityConstant.UlidAbsoluteLength)
            .ValueGeneratedNever();

        builder.Property(x => x.Type)
            .HasColumnName("type")
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(x => x.Payload)
            .HasColumnName("payload")
            .HasColumnType("jsonb")
            .IsRequired();

        builder.Property(x => x.OccurredOn)
            .HasColumnName("occurred_on")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.Property(x => x.ProcessedAt)
            .HasColumnName("processed_at")
            .HasColumnType("timestamptz")
            .IsRequired(false);

        builder.Property(x => x.Attempts)
            .HasColumnName("attempts")
            .HasDefaultValue(0)
            .IsRequired();

        builder.Property(x => x.Error)
            .HasColumnName("error")
            .HasMaxLength(1000)
            .IsRequired(false);
    }
}
