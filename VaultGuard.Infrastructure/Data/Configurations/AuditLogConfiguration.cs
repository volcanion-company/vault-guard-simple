using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VaultGuard.Domain.Entities;

namespace VaultGuard.Infrastructure.Data.Configurations;

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("audit_logs");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(e => e.UserId)
            .HasColumnName("user_id");

        builder.HasIndex(e => e.UserId)
            .HasDatabaseName("ix_audit_logs_user_id")
            .HasFilter("user_id IS NOT NULL");

        builder.Property(e => e.EventType)
            .HasColumnName("event_type")
            .IsRequired();

        builder.HasIndex(e => e.EventType)
            .HasDatabaseName("ix_audit_logs_event_type");

        builder.Property(e => e.EntityType)
            .HasColumnName("entity_type")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(e => e.EntityId)
            .HasColumnName("entity_id");

        builder.HasIndex(e => new { e.EntityType, e.EntityId })
            .HasDatabaseName("ix_audit_logs_entity");

        builder.Property(e => e.IpAddress)
            .HasColumnName("ip_address")
            .HasMaxLength(45); // IPv6 max length

        builder.Property(e => e.UserAgent)
            .HasColumnName("user_agent")
            .HasMaxLength(500);

        builder.Property(e => e.CorrelationId)
            .HasColumnName("correlation_id")
            .HasMaxLength(64);

        builder.HasIndex(e => e.CorrelationId)
            .HasDatabaseName("ix_audit_logs_correlation_id")
            .HasFilter("correlation_id IS NOT NULL");

        builder.Property(e => e.Details)
            .HasColumnName("details")
            .HasColumnType("jsonb");

        builder.Property(e => e.Success)
            .HasColumnName("success")
            .IsRequired();

        builder.Property(e => e.ErrorMessage)
            .HasColumnName("error_message")
            .HasMaxLength(1000);

        builder.Property(e => e.GeoLocation)
            .HasColumnName("geo_location")
            .HasMaxLength(200);

        builder.Property(e => e.DeviceFingerprint)
            .HasColumnName("device_fingerprint")
            .HasMaxLength(256);

        // Audit fields (only CreatedAt used for append-only audit log)
        builder.Property(e => e.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.HasIndex(e => e.CreatedAt)
            .HasDatabaseName("ix_audit_logs_created_at");

        builder.Property(e => e.UpdatedAt)
            .HasColumnName("updated_at");

        builder.Property(e => e.IsDeleted)
            .HasColumnName("is_deleted")
            .HasDefaultValue(false);

        builder.Property(e => e.DeletedAt)
            .HasColumnName("deleted_at");

        // Composite index for common query patterns
        builder.HasIndex(e => new { e.UserId, e.CreatedAt })
            .HasDatabaseName("ix_audit_logs_user_created")
            .IsDescending(false, true);

        builder.HasIndex(e => new { e.EventType, e.CreatedAt })
            .HasDatabaseName("ix_audit_logs_event_created")
            .IsDescending(false, true);

        // Relationships
        builder.HasOne(e => e.User)
            .WithMany(u => u.AuditLogs)
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
