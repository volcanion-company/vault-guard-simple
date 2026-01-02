using FluentValidation;
using VaultGuard.Services.DTOs.Auth;

namespace VaultGuard.Api.Validators;

public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("Invalid email format.")
            .MaximumLength(320).WithMessage("Email must not exceed 320 characters.");

        RuleFor(x => x.DisplayName)
            .NotEmpty().WithMessage("Display name is required.")
            .MaximumLength(100).WithMessage("Display name must not exceed 100 characters.");

        RuleFor(x => x.ClientPasswordHash)
            .NotEmpty().WithMessage("Password hash is required.")
            .Must(BeValidBase64).WithMessage("Password hash must be valid Base64.");

        RuleFor(x => x.EncryptionKeySalt)
            .NotEmpty().WithMessage("Encryption key salt is required.")
            .Must(BeValidBase64).WithMessage("Encryption key salt must be valid Base64.");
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
}

public class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("Invalid email format.");

        RuleFor(x => x.ClientPasswordHash)
            .NotEmpty().WithMessage("Password hash is required.")
            .Must(BeValidBase64).WithMessage("Password hash must be valid Base64.");

        RuleFor(x => x.TwoFactorCode)
            .Length(6).WithMessage("Two-factor code must be 6 digits.")
            .Matches(@"^\d{6}$").WithMessage("Two-factor code must contain only digits.")
            .When(x => !string.IsNullOrWhiteSpace(x.TwoFactorCode));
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
}

public class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequest>
{
    public ChangePasswordRequestValidator()
    {
        RuleFor(x => x.CurrentClientPasswordHash)
            .NotEmpty().WithMessage("Current password hash is required.")
            .Must(BeValidBase64).WithMessage("Current password hash must be valid Base64.");

        RuleFor(x => x.NewClientPasswordHash)
            .NotEmpty().WithMessage("New password hash is required.")
            .Must(BeValidBase64).WithMessage("New password hash must be valid Base64.");

        RuleFor(x => x.NewEncryptionKeySalt)
            .NotEmpty().WithMessage("New encryption key salt is required.")
            .Must(BeValidBase64).WithMessage("New encryption key salt must be valid Base64.");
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
}

public class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequest>
{
    public ResetPasswordRequestValidator()
    {
        RuleFor(x => x.Token)
            .NotEmpty().WithMessage("Reset token is required.");

        RuleFor(x => x.NewClientPasswordHash)
            .NotEmpty().WithMessage("New password hash is required.")
            .Must(BeValidBase64).WithMessage("New password hash must be valid Base64.");

        RuleFor(x => x.NewEncryptionKeySalt)
            .NotEmpty().WithMessage("New encryption key salt is required.")
            .Must(BeValidBase64).WithMessage("New encryption key salt must be valid Base64.");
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
}
