using FluentValidation;
using VaultGuard.Domain.Constants;
using VaultGuard.Services.DTOs.Vault;

namespace VaultGuard.Api.Validators;

public class CreateVaultItemRequestValidator : AbstractValidator<CreateVaultItemRequest>
{
    public CreateVaultItemRequestValidator()
    {
        RuleFor(x => x.ItemType)
            .IsInEnum().WithMessage("Invalid item type.");

        RuleFor(x => x.EncryptedName)
            .NotEmpty().WithMessage("Encrypted name is required.")
            .Must(BeValidBase64).WithMessage("Encrypted name must be valid Base64.")
            .Must(BeWithinSizeLimit).WithMessage($"Encrypted name exceeds maximum size of {SecurityConstants.MaxEncryptedNameSize} bytes.");

        RuleFor(x => x.NameNonce)
            .NotEmpty().WithMessage("Name nonce is required.")
            .Must(BeValidBase64).WithMessage("Name nonce must be valid Base64.")
            .Must(x => BeValidNonce(x, SecurityConstants.AesNonceSize)).WithMessage($"Name nonce must be exactly {SecurityConstants.AesNonceSize} bytes.");

        RuleFor(x => x.EncryptedData)
            .NotEmpty().WithMessage("Encrypted data is required.")
            .Must(BeValidBase64).WithMessage("Encrypted data must be valid Base64.")
            .Must(x => BeWithinDataSizeLimit(x, SecurityConstants.MaxEncryptedDataSize)).WithMessage($"Encrypted data exceeds maximum size of {SecurityConstants.MaxEncryptedDataSize} bytes.");

        RuleFor(x => x.DataNonce)
            .NotEmpty().WithMessage("Data nonce is required.")
            .Must(BeValidBase64).WithMessage("Data nonce must be valid Base64.")
            .Must(x => BeValidNonce(x, SecurityConstants.AesNonceSize)).WithMessage($"Data nonce must be exactly {SecurityConstants.AesNonceSize} bytes.");

        RuleFor(x => x.AuthTag)
            .NotEmpty().WithMessage("Auth tag is required.")
            .Must(BeValidBase64).WithMessage("Auth tag must be valid Base64.")
            .Must(x => BeValidNonce(x, SecurityConstants.AesTagSize)).WithMessage($"Auth tag must be exactly {SecurityConstants.AesTagSize} bytes.");

        When(x => x.EncryptedCustomFields != null, () =>
        {
            RuleFor(x => x.EncryptedCustomFields)
                .Must(BeValidBase64!).WithMessage("Encrypted custom fields must be valid Base64.")
                .Must(x => BeWithinDataSizeLimit(x!, SecurityConstants.MaxEncryptedCustomFieldsSize)).WithMessage($"Encrypted custom fields exceed maximum size of {SecurityConstants.MaxEncryptedCustomFieldsSize} bytes.");
        });

        When(x => x.CustomFieldsNonce != null, () =>
        {
            RuleFor(x => x.CustomFieldsNonce)
                .Must(BeValidBase64!).WithMessage("Custom fields nonce must be valid Base64.")
                .Must(x => BeValidNonce(x!, SecurityConstants.AesNonceSize)).WithMessage($"Custom fields nonce must be exactly {SecurityConstants.AesNonceSize} bytes.");
        });
    }

    private bool BeValidBase64(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return false;

        try
        {
            Convert.FromBase64String(value);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private bool BeWithinSizeLimit(string base64Value)
    {
        try
        {
            var bytes = Convert.FromBase64String(base64Value);
            return bytes.Length <= SecurityConstants.MaxEncryptedNameSize;
        }
        catch
        {
            return false;
        }
    }

    private bool BeWithinDataSizeLimit(string base64Value, int maxSize)
    {
        try
        {
            var bytes = Convert.FromBase64String(base64Value);
            return bytes.Length <= maxSize;
        }
        catch
        {
            return false;
        }
    }

    private bool BeValidNonce(string base64Value, int expectedSize)
    {
        try
        {
            var bytes = Convert.FromBase64String(base64Value);
            return bytes.Length == expectedSize;
        }
        catch
        {
            return false;
        }
    }
}

public class UpdateVaultItemRequestValidator : AbstractValidator<UpdateVaultItemRequest>
{
    public UpdateVaultItemRequestValidator()
    {
        RuleFor(x => x.EncryptedName)
            .NotEmpty().WithMessage("Encrypted name is required.")
            .Must(BeValidBase64).WithMessage("Encrypted name must be valid Base64.")
            .Must(BeWithinSizeLimit).WithMessage($"Encrypted name exceeds maximum size of {SecurityConstants.MaxEncryptedNameSize} bytes.");

        RuleFor(x => x.NameNonce)
            .NotEmpty().WithMessage("Name nonce is required.")
            .Must(BeValidBase64).WithMessage("Name nonce must be valid Base64.")
            .Must(x => BeValidNonce(x, SecurityConstants.AesNonceSize)).WithMessage($"Name nonce must be exactly {SecurityConstants.AesNonceSize} bytes.");

        RuleFor(x => x.EncryptedData)
            .NotEmpty().WithMessage("Encrypted data is required.")
            .Must(BeValidBase64).WithMessage("Encrypted data must be valid Base64.")
            .Must(x => BeWithinDataSizeLimit(x, SecurityConstants.MaxEncryptedDataSize)).WithMessage($"Encrypted data exceeds maximum size of {SecurityConstants.MaxEncryptedDataSize} bytes.");

        RuleFor(x => x.DataNonce)
            .NotEmpty().WithMessage("Data nonce is required.")
            .Must(BeValidBase64).WithMessage("Data nonce must be valid Base64.")
            .Must(x => BeValidNonce(x, SecurityConstants.AesNonceSize)).WithMessage($"Data nonce must be exactly {SecurityConstants.AesNonceSize} bytes.");

        RuleFor(x => x.AuthTag)
            .NotEmpty().WithMessage("Auth tag is required.")
            .Must(BeValidBase64).WithMessage("Auth tag must be valid Base64.")
            .Must(x => BeValidNonce(x, SecurityConstants.AesTagSize)).WithMessage($"Auth tag must be exactly {SecurityConstants.AesTagSize} bytes.");

        RuleFor(x => x.ExpectedVersion)
            .GreaterThan(0).WithMessage("Expected version must be greater than 0.");

        When(x => x.EncryptedCustomFields != null, () =>
        {
            RuleFor(x => x.EncryptedCustomFields)
                .Must(BeValidBase64!).WithMessage("Encrypted custom fields must be valid Base64.")
                .Must(x => BeWithinDataSizeLimit(x!, SecurityConstants.MaxEncryptedCustomFieldsSize)).WithMessage($"Encrypted custom fields exceed maximum size of {SecurityConstants.MaxEncryptedCustomFieldsSize} bytes.");
        });

        When(x => x.CustomFieldsNonce != null, () =>
        {
            RuleFor(x => x.CustomFieldsNonce)
                .Must(BeValidBase64!).WithMessage("Custom fields nonce must be valid Base64.")
                .Must(x => BeValidNonce(x!, SecurityConstants.AesNonceSize)).WithMessage($"Custom fields nonce must be exactly {SecurityConstants.AesNonceSize} bytes.");
        });
    }

    private bool BeValidBase64(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return false;

        try
        {
            Convert.FromBase64String(value);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private bool BeWithinSizeLimit(string base64Value)
    {
        try
        {
            var bytes = Convert.FromBase64String(base64Value);
            return bytes.Length <= SecurityConstants.MaxEncryptedNameSize;
        }
        catch
        {
            return false;
        }
    }

    private bool BeWithinDataSizeLimit(string base64Value, int maxSize)
    {
        try
        {
            var bytes = Convert.FromBase64String(base64Value);
            return bytes.Length <= maxSize;
        }
        catch
        {
            return false;
        }
    }

    private bool BeValidNonce(string base64Value, int expectedSize)
    {
        try
        {
            var bytes = Convert.FromBase64String(base64Value);
            return bytes.Length == expectedSize;
        }
        catch
        {
            return false;
        }
    }
}

public class CreateFolderRequestValidator : AbstractValidator<CreateFolderRequest>
{
    public CreateFolderRequestValidator()
    {
        RuleFor(x => x.EncryptedName)
            .NotEmpty().WithMessage("Encrypted folder name is required.")
            .Must(BeValidBase64).WithMessage("Encrypted name must be valid Base64.")
            .Must(BeWithinSizeLimit).WithMessage($"Encrypted folder name exceeds maximum size of {SecurityConstants.MaxEncryptedFolderNameSize} bytes.");

        RuleFor(x => x.NameNonce)
            .NotEmpty().WithMessage("Name nonce is required.")
            .Must(BeValidBase64).WithMessage("Name nonce must be valid Base64.")
            .Must(x => BeValidNonce(x, SecurityConstants.AesNonceSize)).WithMessage($"Name nonce must be exactly {SecurityConstants.AesNonceSize} bytes.");
    }

    private bool BeValidBase64(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return false;

        try
        {
            Convert.FromBase64String(value);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private bool BeWithinSizeLimit(string base64Value)
    {
        try
        {
            var bytes = Convert.FromBase64String(base64Value);
            return bytes.Length <= SecurityConstants.MaxEncryptedFolderNameSize;
        }
        catch
        {
            return false;
        }
    }

    private bool BeValidNonce(string base64Value, int expectedSize)
    {
        try
        {
            var bytes = Convert.FromBase64String(base64Value);
            return bytes.Length == expectedSize;
        }
        catch
        {
            return false;
        }
    }
}

public class UpdateFolderRequestValidator : AbstractValidator<UpdateFolderRequest>
{
    public UpdateFolderRequestValidator()
    {
        RuleFor(x => x.EncryptedName)
            .NotEmpty().WithMessage("Encrypted folder name is required.")
            .Must(BeValidBase64).WithMessage("Encrypted name must be valid Base64.")
            .Must(BeWithinSizeLimit).WithMessage($"Encrypted folder name exceeds maximum size of {SecurityConstants.MaxEncryptedFolderNameSize} bytes.");

        RuleFor(x => x.NameNonce)
            .NotEmpty().WithMessage("Name nonce is required.")
            .Must(BeValidBase64).WithMessage("Name nonce must be valid Base64.")
            .Must(x => BeValidNonce(x, SecurityConstants.AesNonceSize)).WithMessage($"Name nonce must be exactly {SecurityConstants.AesNonceSize} bytes.");
    }

    private bool BeValidBase64(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return false;

        try
        {
            Convert.FromBase64String(value);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private bool BeWithinSizeLimit(string base64Value)
    {
        try
        {
            var bytes = Convert.FromBase64String(base64Value);
            return bytes.Length <= SecurityConstants.MaxEncryptedFolderNameSize;
        }
        catch
        {
            return false;
        }
    }

    private bool BeValidNonce(string base64Value, int expectedSize)
    {
        try
        {
            var bytes = Convert.FromBase64String(base64Value);
            return bytes.Length == expectedSize;
        }
        catch
        {
            return false;
        }
    }
}
