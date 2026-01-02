using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VaultGuard.Domain.Entities;

namespace VaultGuard.Infrastructure.Data.Configurations;

public class VaultItemHistoryConfiguration : IEntityTypeConfiguration<VaultItemHistory>
{
    public void Configure(EntityTypeBuilder<VaultItemHistory> builder)
    {
        builder.ToTable("vault_item_history");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(e => e.VaultItemId)
            .HasColumnName("vault_item_id")
            .IsRequired();

        builder.HasIndex(e => e.VaultItemId)
            .HasDatabaseName("ix_vault_item_history_vault_item_id");

        builder.Property(e => e.EncryptedData)
            .HasColumnName("encrypted_data")
            .IsRequired();

        builder.Property(e => e.DataNonce)
            .HasColumnName("data_nonce")
            .IsRequired();

        builder.Property(e => e.AuthTag)
            .HasColumnName("auth_tag")
            .IsRequired();

        builder.Property(e => e.ArchivedAt)
            .HasColumnName("archived_at")
            .IsRequired();

        builder.HasIndex(e => e.ArchivedAt)
            .HasDatabaseName("ix_vault_item_history_archived_at");

        // Audit fields (only CreatedAt is used for history)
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

        // Relationships
        builder.HasOne(e => e.VaultItem)
            .WithMany(vi => vi.History)
            .HasForeignKey(e => e.VaultItemId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
