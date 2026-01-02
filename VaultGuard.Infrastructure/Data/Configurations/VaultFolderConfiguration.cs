using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VaultGuard.Domain.Entities;

namespace VaultGuard.Infrastructure.Data.Configurations;

public class VaultFolderConfiguration : IEntityTypeConfiguration<VaultFolder>
{
    public void Configure(EntityTypeBuilder<VaultFolder> builder)
    {
        builder.ToTable("vault_folders");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(e => e.VaultId)
            .HasColumnName("vault_id")
            .IsRequired();

        builder.HasIndex(e => e.VaultId)
            .HasDatabaseName("ix_vault_folders_vault_id");

        builder.Property(e => e.ParentFolderId)
            .HasColumnName("parent_folder_id");

        builder.HasIndex(e => e.ParentFolderId)
            .HasDatabaseName("ix_vault_folders_parent_folder_id")
            .HasFilter("parent_folder_id IS NOT NULL");

        builder.Property(e => e.EncryptedName)
            .HasColumnName("encrypted_name")
            .IsRequired();

        builder.Property(e => e.NameNonce)
            .HasColumnName("name_nonce")
            .IsRequired();

        builder.Property(e => e.SortOrder)
            .HasColumnName("sort_order")
            .HasDefaultValue(0);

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

        // Relationships
        builder.HasOne(e => e.Vault)
            .WithMany(v => v.Folders)
            .HasForeignKey(e => e.VaultId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(e => e.ParentFolder)
            .WithMany(f => f.ChildFolders)
            .HasForeignKey(e => e.ParentFolderId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
