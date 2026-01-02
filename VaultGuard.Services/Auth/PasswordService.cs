using Microsoft.Extensions.Logging;
using VaultGuard.Domain.Entities;
using VaultGuard.Domain.Enums;
using VaultGuard.Infrastructure.Repositories;
using VaultGuard.Infrastructure.UnitOfWork;
using VaultGuard.Services.Audit;
using VaultGuard.Services.Cryptography;
using VaultGuard.Services.DTOs.Auth;
using VaultGuard.Services.Results;

namespace VaultGuard.Services.Auth;

/// <summary>
/// Service for managing password operations.
/// </summary>
public class PasswordService : IPasswordService
{
    private readonly IUserRepository _userRepository;
    private readonly IUserSessionRepository _sessionRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICryptographyService _cryptography;
    private readonly IAuditService _auditService;
    private readonly ITokenBlacklistService _tokenBlacklistService;
    private readonly ILogger<PasswordService> _logger;

    public PasswordService(
        IUserRepository userRepository,
        IUserSessionRepository sessionRepository,
        IUnitOfWork unitOfWork,
        ICryptographyService cryptography,
        IAuditService auditService,
        ITokenBlacklistService tokenBlacklistService,
        ILogger<PasswordService> logger)
    {
        _userRepository = userRepository;
        _sessionRepository = sessionRepository;
        _unitOfWork = unitOfWork;
        _cryptography = cryptography;
        _auditService = auditService;
        _tokenBlacklistService = tokenBlacklistService;
        _logger = logger;
    }

    public async Task<ServiceResult<bool>> ValidatePasswordAsync(
        Guid userId,
        string clientPasswordHash,
        CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(userId, cancellationToken);
        if (user == null)
        {
            return ServiceResult<bool>.NotFound("User not found.");
        }

        byte[] hashBytes;
        try
        {
            hashBytes = Convert.FromBase64String(clientPasswordHash);
        }
        catch (FormatException)
        {
            return ServiceResult<bool>.Success(false);
        }

        var computedHash = _cryptography.DeriveKeyWithDefaults(
            Convert.ToBase64String(hashBytes),
            user.PasswordSalt);

        return ServiceResult<bool>.Success(
            _cryptography.ConstantTimeEquals(computedHash, user.PasswordHash));
    }

    public async Task<ServiceResult> ChangePasswordAsync(
        Guid userId,
        ChangePasswordRequest request,
        string ipAddress,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Changing password for user: {UserId}", userId);

        var user = await _userRepository.GetByIdAsync(userId, cancellationToken);
        if (user == null)
        {
            return ServiceResult.NotFound("User not found.");
        }

        // Verify current password
        byte[] currentClientPasswordHash;
        try
        {
            currentClientPasswordHash = Convert.FromBase64String(request.CurrentClientPasswordHash);
        }
        catch (FormatException)
        {
            return ServiceResult.ValidationFailure(
                new Dictionary<string, string[]>
                {
                    ["CurrentClientPasswordHash"] = ["Invalid base64 encoding."]
                });
        }

        var computedHash = _cryptography.DeriveKeyWithDefaults(
            Convert.ToBase64String(currentClientPasswordHash),
            user.PasswordSalt);

        if (!_cryptography.ConstantTimeEquals(computedHash, user.PasswordHash))
        {
            _logger.LogWarning("Password change failed: Invalid current password for user: {UserId}", userId);

            await _auditService.LogAsync(new AuditEntry
            {
                UserId = userId,
                EventType = AuditEventType.PasswordChangeFailed,
                EntityType = nameof(User),
                EntityId = userId,
                IpAddress = ipAddress,
                Success = false,
                ErrorMessage = "Invalid current password"
            }, cancellationToken);

            return ServiceResult.Unauthorized("Current password is incorrect.");
        }

        // Decode and validate new password hash
        byte[] newClientPasswordHash;
        byte[] newEncryptionKeySalt;

        try
        {
            newClientPasswordHash = Convert.FromBase64String(request.NewClientPasswordHash);
            newEncryptionKeySalt = Convert.FromBase64String(request.NewEncryptionKeySalt);
        }
        catch (FormatException)
        {
            return ServiceResult.ValidationFailure(
                new Dictionary<string, string[]>
                {
                    ["NewClientPasswordHash"] = ["Invalid base64 encoding."]
                });
        }

        // Generate new server-side password salt and hash
        var newServerSalt = _cryptography.GenerateSalt();
        var newServerPasswordHash = _cryptography.DeriveKeyWithDefaults(
            Convert.ToBase64String(newClientPasswordHash),
            newServerSalt);

        // Update user password
        user.PasswordHash = newServerPasswordHash;
        user.PasswordSalt = newServerSalt;
        user.EncryptionKeySalt = newEncryptionKeySalt;

        _userRepository.Update(user);

        // Blacklist all user tokens immediately
        await _tokenBlacklistService.BlacklistAllUserTokensAsync(userId, cancellationToken);

        // Revoke all other sessions (keep current session active)
        await _sessionRepository.RevokeAllSessionsAsync(
            userId, 
            "Password changed", 
            cancellationToken,
            exceptCurrentSession: true);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync(new AuditEntry
        {
            UserId = userId,
            EventType = AuditEventType.PasswordChanged,
            EntityType = nameof(User),
            EntityId = userId,
            IpAddress = ipAddress,
            Success = true
        }, cancellationToken);

        _logger.LogInformation("Password changed successfully for user: {UserId}", userId);

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> RequestPasswordResetAsync(
        RequestPasswordResetRequest request,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Password reset requested for email: {Email}", request.Email);

        var user = await _userRepository.GetByEmailAsync(request.Email, cancellationToken);
        
        // Don't reveal if user exists or not (security best practice)
        if (user == null)
        {
            _logger.LogWarning("Password reset requested for non-existent email: {Email}", request.Email);
            
            await _auditService.LogAsync(new AuditEntry
            {
                UserId = null,
                EventType = AuditEventType.PasswordResetRequested,
                EntityType = nameof(User),
                EntityId = null,
                IpAddress = null,
                Success = false,
                ErrorMessage = "Email not found",
                Details = new { Email = request.Email }
            }, cancellationToken);

            // Return success to prevent email enumeration
            return ServiceResult.Success();
        }

        // Generate reset token (32 bytes = 256 bits)
        var tokenBytes = new byte[32];
        using var rng = System.Security.Cryptography.RandomNumberGenerator.Create();
        rng.GetBytes(tokenBytes);
        var token = Convert.ToBase64String(tokenBytes);

        user.PasswordResetToken = token;
        user.PasswordResetTokenExpiry = DateTime.UtcNow.AddHours(1); // 1-hour expiry

        _userRepository.Update(user);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync(new AuditEntry
        {
            UserId = user.Id,
            EventType = AuditEventType.PasswordResetRequested,
            EntityType = nameof(User),
            EntityId = user.Id,
            IpAddress = null,
            Success = true
        }, cancellationToken);

        // TODO: Send email with reset link
        // var resetLink = $"{baseUrl}/reset-password?token={Uri.EscapeDataString(token)}";
        // await _emailService.SendPasswordResetEmailAsync(user.Email, resetLink);

        _logger.LogInformation("Password reset token generated for user: {UserId}", user.Id);

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> ResetPasswordAsync(
        ResetPasswordRequest request,
        string ipAddress,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Resetting password with token");

        if (string.IsNullOrWhiteSpace(request.Token))
        {
            return ServiceResult.ValidationFailure(
                new Dictionary<string, string[]>
                {
                    ["Token"] = ["Reset token is required."]
                });
        }

        var user = await _userRepository.GetByPasswordResetTokenAsync(request.Token, cancellationToken);
        if (user == null)
        {
            _logger.LogWarning("Invalid password reset token");
            return ServiceResult.Unauthorized("Invalid or expired reset token.");
        }

        if (user.PasswordResetTokenExpiry == null || DateTime.UtcNow > user.PasswordResetTokenExpiry)
        {
            _logger.LogWarning("Expired password reset token for user: {UserId}", user.Id);
            return ServiceResult.Unauthorized("Reset token has expired.");
        }

        // Decode and validate new password hash
        byte[] newClientPasswordHash;
        byte[] newEncryptionKeySalt;

        try
        {
            newClientPasswordHash = Convert.FromBase64String(request.NewClientPasswordHash);
            newEncryptionKeySalt = Convert.FromBase64String(request.NewEncryptionKeySalt);
        }
        catch (FormatException)
        {
            return ServiceResult.ValidationFailure(
                new Dictionary<string, string[]>
                {
                    ["NewClientPasswordHash"] = ["Invalid base64 encoding."]
                });
        }

        // Generate new server-side password salt and hash
        var newServerSalt = _cryptography.GenerateSalt();
        var newServerPasswordHash = _cryptography.DeriveKeyWithDefaults(
            Convert.ToBase64String(newClientPasswordHash),
            newServerSalt);

        // Update user password
        user.PasswordHash = newServerPasswordHash;
        user.PasswordSalt = newServerSalt;
        user.EncryptionKeySalt = newEncryptionKeySalt;
        user.PasswordResetToken = null;
        user.PasswordResetTokenExpiry = null;
        
        // Reset failed login attempts
        user.FailedLoginAttempts = 0;
        user.LockoutEnd = null;

        _userRepository.Update(user);

        // Blacklist all user tokens
        await _tokenBlacklistService.BlacklistAllUserTokensAsync(user.Id, cancellationToken);

        // Revoke all existing sessions
        await _sessionRepository.RevokeAllSessionsAsync(user.Id, "Password reset", cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync(new AuditEntry
        {
            UserId = user.Id,
            EventType = AuditEventType.PasswordChanged,
            EntityType = nameof(User),
            EntityId = user.Id,
            IpAddress = ipAddress,
            Success = true,
            Details = new { Reason = "Password reset" }
        }, cancellationToken);

        _logger.LogInformation("Password reset successfully for user: {UserId}", user.Id);

        return ServiceResult.Success();
    }
}
