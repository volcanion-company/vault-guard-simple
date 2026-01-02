using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VaultGuard.Domain.Entities;

namespace VaultGuard.Infrastructure.Data.Configurations;

public class UserSessionConfiguration : IEntityTypeConfiguration<UserSession>
{
    public void Configure(EntityTypeBuilder<UserSession> builder)
    {
        builder.ToTable("user_sessions");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(e => e.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        builder.HasIndex(e => e.UserId)
            .HasDatabaseName("ix_user_sessions_user_id");

        builder.Property(e => e.RefreshTokenHash)
            .HasColumnName("refresh_token_hash")
            .IsRequired();

        builder.Property(e => e.ExpiresAt)
            .HasColumnName("expires_at")
            .IsRequired();

        builder.HasIndex(e => e.ExpiresAt)
            .HasDatabaseName("ix_user_sessions_expires_at");

        builder.Property(e => e.DeviceIdentifier)
            .HasColumnName("device_identifier")
            .HasMaxLength(256);

        builder.Property(e => e.DeviceName)
            .HasColumnName("device_name")
            .HasMaxLength(200);

        builder.Property(e => e.IpAddress)
            .HasColumnName("ip_address")
            .HasMaxLength(45);

        builder.Property(e => e.LastActivityAt)
            .HasColumnName("last_activity_at")
            .IsRequired();

        builder.Property(e => e.IsRevoked)
            .HasColumnName("is_revoked")
            .HasDefaultValue(false);

        builder.HasIndex(e => e.IsRevoked)
            .HasDatabaseName("ix_user_sessions_is_revoked")
            .HasFilter("is_revoked = true");

        builder.Property(e => e.RevokedAt)
            .HasColumnName("revoked_at");

        builder.Property(e => e.RevocationReason)
            .HasColumnName("revocation_reason")
            .HasMaxLength(500);

        // Audit fields
        builder.Property(e => e.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(e => e.UpdatedAt)
            .HasColumnName("updated_at");

        builder.Property(e => e.IsDeleted)
            .HasColumnName("is_deleted")
            .HasDefaultValue(false);

        builder.Property(e => e.DeletedAt)
            .HasColumnName("deleted_at");

        // Composite index for session lookup
        builder.HasIndex(e => new { e.UserId, e.IsRevoked, e.ExpiresAt })
            .HasDatabaseName("ix_user_sessions_user_revoked_expires");

        // Relationships
        builder.HasOne(e => e.User)
            .WithMany(u => u.Sessions)
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
