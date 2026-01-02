using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VaultGuard.Domain.Entities;

namespace VaultGuard.Infrastructure.Data.Configurations;

public class VaultItemConfiguration : IEntityTypeConfiguration<VaultItem>
{
    public void Configure(EntityTypeBuilder<VaultItem> builder)
    {
        builder.ToTable("vault_items");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(e => e.VaultId)
            .HasColumnName("vault_id")
            .IsRequired();

        builder.HasIndex(e => e.VaultId)
            .HasDatabaseName("ix_vault_items_vault_id");

        builder.Property(e => e.FolderId)
            .HasColumnName("folder_id");

        builder.HasIndex(e => e.FolderId)
            .HasDatabaseName("ix_vault_items_folder_id")
            .HasFilter("folder_id IS NOT NULL");

        builder.Property(e => e.ItemType)
            .HasColumnName("item_type")
            .IsRequired();

        builder.HasIndex(e => e.ItemType)
            .HasDatabaseName("ix_vault_items_item_type");

        builder.Property(e => e.EncryptedName)
            .HasColumnName("encrypted_name")
            .IsRequired();

        builder.Property(e => e.NameNonce)
            .HasColumnName("name_nonce")
            .IsRequired();

        builder.Property(e => e.EncryptedData)
            .HasColumnName("encrypted_data")
            .IsRequired();

        builder.Property(e => e.DataNonce)
            .HasColumnName("data_nonce")
            .IsRequired();

        builder.Property(e => e.AuthTag)
            .HasColumnName("auth_tag")
            .IsRequired();

        builder.Property(e => e.IsFavorite)
            .HasColumnName("is_favorite")
            .HasDefaultValue(false);

        builder.HasIndex(e => e.IsFavorite)
            .HasDatabaseName("ix_vault_items_is_favorite")
            .HasFilter("is_favorite = true");

        builder.Property(e => e.SortOrder)
            .HasColumnName("sort_order")
            .HasDefaultValue(0);

        builder.Property(e => e.Version)
            .HasColumnName("version")
            .IsConcurrencyToken()
            .HasDefaultValue(1L);

        builder.Property(e => e.EncryptedCustomFields)
            .HasColumnName("encrypted_custom_fields");

        builder.Property(e => e.CustomFieldsNonce)
            .HasColumnName("custom_fields_nonce");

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

        // Composite index for efficient vault querying
        builder.HasIndex(e => new { e.VaultId, e.IsDeleted, e.ItemType })
            .HasDatabaseName("ix_vault_items_vault_deleted_type");

        // Relationships
        builder.HasOne(e => e.Vault)
            .WithMany(v => v.Items)
            .HasForeignKey(e => e.VaultId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(e => e.Folder)
            .WithMany(f => f.Items)
            .HasForeignKey(e => e.FolderId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
