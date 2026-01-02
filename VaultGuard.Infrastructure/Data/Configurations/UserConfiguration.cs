using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VaultGuard.Domain.Entities;

// Note: ToTable, HasColumnName, HasDatabaseName are extension methods from Microsoft.EntityFrameworkCore

namespace VaultGuard.Infrastructure.Data.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(e => e.Email)
            .HasColumnName("email")
            .HasMaxLength(320)
            .IsRequired();

        builder.HasIndex(e => e.Email)
            .IsUnique()
            .HasDatabaseName("ix_users_email");

        builder.Property(e => e.NormalizedEmail)
            .HasColumnName("normalized_email")
            .HasMaxLength(320)
            .IsRequired();

        builder.HasIndex(e => e.NormalizedEmail)
            .IsUnique()
            .HasDatabaseName("ix_users_normalized_email");

        builder.Property(e => e.DisplayName)
            .HasColumnName("display_name")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(e => e.PasswordHash)
            .HasColumnName("password_hash")
            .IsRequired();

        builder.Property(e => e.PasswordSalt)
            .HasColumnName("password_salt")
            .IsRequired();

        builder.Property(e => e.EncryptionKeySalt)
            .HasColumnName("encryption_key_salt")
            .IsRequired();

        builder.Property(e => e.KeyDerivationIterations)
            .HasColumnName("key_derivation_iterations")
            .IsRequired();

        builder.Property(e => e.KeyDerivationMemoryCost)
            .HasColumnName("key_derivation_memory_cost")
            .IsRequired();

        builder.Property(e => e.KeyDerivationParallelism)
            .HasColumnName("key_derivation_parallelism")
            .IsRequired();

        builder.Property(e => e.EmailVerified)
            .HasColumnName("email_verified")
            .HasDefaultValue(false);

        builder.Property(e => e.EmailVerificationToken)
            .HasColumnName("email_verification_token")
            .HasMaxLength(256);

        builder.Property(e => e.EmailVerificationTokenExpiry)
            .HasColumnName("email_verification_token_expiry");

        builder.Property(e => e.PasswordResetToken)
            .HasColumnName("password_reset_token")
            .HasMaxLength(256);

        builder.Property(e => e.PasswordResetTokenExpiry)
            .HasColumnName("password_reset_token_expiry");

        builder.Property(e => e.FailedLoginAttempts)
            .HasColumnName("failed_login_attempts")
            .HasDefaultValue(0);

        builder.Property(e => e.LockoutEnd)
            .HasColumnName("lockout_end");

        builder.Property(e => e.TwoFactorEnabled)
            .HasColumnName("two_factor_enabled")
            .HasDefaultValue(false);

        builder.Property(e => e.TwoFactorSecret)
            .HasColumnName("two_factor_secret");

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

        // Index for lockout queries
        builder.HasIndex(e => e.LockoutEnd)
            .HasDatabaseName("ix_users_lockout_end")
            .HasFilter("lockout_end IS NOT NULL");
    }
}
