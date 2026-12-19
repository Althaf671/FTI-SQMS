using FTI.SQMS.Web.Infrastructures.Identity;
using FTI.SQMS.Web.SharedKernel.Constants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FTI.SQMS.Web.Infrastructures.Persistance.Configurations;

internal sealed class UserSessionConfiguration : IEntityTypeConfiguration<UserSession>
{
    public void Configure(EntityTypeBuilder<UserSession> builder)
    {
        builder.ToTable("user_session");
        builder.HasKey(x => x.Id);

        builder.HasIndex(x => x.LastActiveAt);
        builder.HasIndex(x => new { x.AppUserId, x.IsRevoked });

        builder.Property(x => x.Id)
            .HasColumnName("user_session_id")
            .HasMaxLength(EntityConstant.UlidAbsoluteLength)
            .ValueGeneratedNever();

        builder.Property(x => x.IpAddress)
            .HasColumnName("ip_address")
            .HasColumnType("inet")
            .IsRequired(false);

        builder.Property(x => x.UserAgent)
            .HasColumnName("user_agent")
            .HasMaxLength(512)
            .IsRequired(false);

        builder.Property(x => x.DeviceLabel)
            .HasColumnName("device_label")
            .HasMaxLength(250)
            .IsRequired();

        builder.Property(x => x.DeviceDetail)
            .HasColumnName("device_detail")
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(x => x.IsRevoked)
            .HasColumnName("is_revoked")
            .IsRequired();

        builder.Property(x => x.RevokedAt)
            .HasColumnName("revoked_at")
            .HasColumnType("timestamptz")
            .IsRequired(false);

        builder.Property(x => x.LastActiveAt)
            .HasColumnName("last_active_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.Property(x => x.LoggedAt)
            .HasColumnName("logged_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.Property(x => x.AppUserId)
            .HasColumnName("app_user_id")
            .HasMaxLength(450)
            .IsRequired();

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.AppUserId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
    }
}