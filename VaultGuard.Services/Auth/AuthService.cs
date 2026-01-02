using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using VaultGuard.Domain.Constants;
using VaultGuard.Domain.Entities;
using VaultGuard.Domain.Enums;
using VaultGuard.Infrastructure.Repositories;
using VaultGuard.Infrastructure.UnitOfWork;
using VaultGuard.Services.Audit;
using VaultGuard.Services.Configuration;
using VaultGuard.Services.Cryptography;
using VaultGuard.Services.DTOs.Auth;
using VaultGuard.Services.Results;

namespace VaultGuard.Services.Auth;

/// <summary>
/// Implementation of authentication service.
/// </summary>
public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IVaultRepository _vaultRepository;
    private readonly IUserSessionRepository _sessionRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICryptographyService _cryptography;
    private readonly IAuditService _auditService;
    private readonly ITwoFactorService _twoFactorService;
    private readonly ITwoFactorTokenStore _twoFactorTokenStore;
    private readonly ITokenBlacklistService _tokenBlacklistService;
    private readonly JwtSettings _jwtSettings;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IUserRepository userRepository,
        IVaultRepository vaultRepository,
        IUserSessionRepository sessionRepository,
        IUnitOfWork unitOfWork,
        ICryptographyService cryptography,
        IAuditService auditService,
        ITwoFactorService twoFactorService,
        ITwoFactorTokenStore twoFactorTokenStore,
        ITokenBlacklistService tokenBlacklistService,
        IOptions<JwtSettings> jwtSettings,
        ILogger<AuthService> logger)
    {
        _userRepository = userRepository;
        _vaultRepository = vaultRepository;
        _sessionRepository = sessionRepository;
        _unitOfWork = unitOfWork;
        _cryptography = cryptography;
        _auditService = auditService;
        _twoFactorService = twoFactorService;
        _twoFactorTokenStore = twoFactorTokenStore;
        _tokenBlacklistService = tokenBlacklistService;
        _jwtSettings = jwtSettings.Value;
        _logger = logger;
    }

    public async Task<ServiceResult<AuthResponse>> RegisterAsync(
        RegisterRequest request,
        string ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Processing registration request for email: {Email}", request.Email);

        // Check if email already exists
        if (await _userRepository.EmailExistsAsync(request.Email, cancellationToken))
        {
            _logger.LogWarning("Registration failed: Email already exists: {Email}", request.Email);
            return ServiceResult<AuthResponse>.Conflict("An account with this email already exists.");
        }

        // Validate request
        var validation = ValidateRegistrationRequest(request);
        if (validation.Count > 0)
        {
            return ServiceResult<AuthResponse>.ValidationFailure(validation);
        }

        // Decode client-provided data
        byte[] clientPasswordHash;
        byte[] encryptionKeySalt;

        try
        {
            clientPasswordHash = Convert.FromBase64String(request.ClientPasswordHash);
            encryptionKeySalt = Convert.FromBase64String(request.EncryptionKeySalt);
        }
        catch (FormatException)
        {
            return ServiceResult<AuthResponse>.ValidationFailure(
                new Dictionary<string, string[]>
                {
                    ["ClientPasswordHash"] = ["Invalid base64 encoding."]
                });
        }

        // Generate server-side password salt and hash
        var serverSalt = _cryptography.GenerateSalt();
        var serverPasswordHash = _cryptography.DeriveKeyWithDefaults(
            Convert.ToBase64String(clientPasswordHash), 
            serverSalt);

        // Create user
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = request.Email.ToLowerInvariant(),
            NormalizedEmail = request.Email.ToUpperInvariant(),
            DisplayName = request.DisplayName,
            PasswordHash = serverPasswordHash,
            PasswordSalt = serverSalt,
            EncryptionKeySalt = encryptionKeySalt,
            KeyDerivationIterations = SecurityConstants.DefaultArgon2Iterations,
            KeyDerivationMemoryCost = SecurityConstants.DefaultArgon2MemoryCost,
            KeyDerivationParallelism = SecurityConstants.DefaultArgon2Parallelism,
            EmailVerified = false,
            EmailVerificationToken = _cryptography.GenerateSecureToken(),
            EmailVerificationTokenExpiry = DateTime.UtcNow.AddHours(24)
        };

        // Create vault for user
        var vault = new Domain.Entities.Vault
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Name = "My Vault",
            Version = 1,
            LastAccessedAt = DateTime.UtcNow
        };

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            await _userRepository.AddAsync(user, ct);
            await _vaultRepository.AddAsync(vault, ct);
        }, cancellationToken);

        // Create session and generate tokens
        var (session, refreshToken) = await CreateSessionAsync(user, ipAddress, userAgent, request.Email, cancellationToken);

        // Log audit event
        await _auditService.LogAsync(new AuditEntry
        {
            UserId = user.Id,
            EventType = AuditEventType.UserRegistered,
            EntityType = nameof(User),
            EntityId = user.Id,
            IpAddress = ipAddress,
            UserAgent = userAgent,
            Success = true,
            Details = new { user.Email }
        }, cancellationToken);

        _logger.LogInformation("User registered successfully: {UserId}", user.Id);

        return ServiceResult<AuthResponse>.Success(CreateAuthResponse(user, session.Id, refreshToken));
    }

    public async Task<ServiceResult<AuthResponse>> LoginAsync(
        LoginRequest request,
        string ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Processing login request for email: {Email}", request.Email);

        var user = await _userRepository.GetByEmailAsync(request.Email, cancellationToken);

        if (user == null)
        {
            _logger.LogWarning("Login failed: User not found for email: {Email}", request.Email);
            
            // Log failed login attempt even when user doesn't exist (for security monitoring)
            await _auditService.LogAsync(new AuditEntry
            {
                UserId = null, // No user found
                EventType = AuditEventType.UserLoginFailed,
                EntityType = nameof(User),
                EntityId = null,
                IpAddress = ipAddress,
                UserAgent = userAgent,
                Success = false,
                ErrorMessage = "User not found",
                Details = new { AttemptedEmail = request.Email }
            }, cancellationToken);

            // Use generic message to prevent user enumeration
            return ServiceResult<AuthResponse>.Unauthorized("Invalid email or password.");
        }

        // Check if account is locked
        if (user.LockoutEnd.HasValue && user.LockoutEnd > DateTime.UtcNow)
        {
            _logger.LogWarning("Login failed: Account locked for user: {UserId}", user.Id);
            
            await _auditService.LogAsync(new AuditEntry
            {
                UserId = user.Id,
                EventType = AuditEventType.UserLoginFailed,
                EntityType = nameof(User),
                EntityId = user.Id,
                IpAddress = ipAddress,
                UserAgent = userAgent,
                Success = false,
                ErrorMessage = "Account is locked"
            }, cancellationToken);

            // Generic message to prevent timing information leakage
            return ServiceResult<AuthResponse>.TooManyRequests(
                "Account is temporarily locked due to multiple failed login attempts. Please try again later.");
        }

        // Validate password
        byte[] clientPasswordHash;
        try
        {
            clientPasswordHash = Convert.FromBase64String(request.ClientPasswordHash);
        }
        catch (FormatException)
        {
            return ServiceResult<AuthResponse>.Unauthorized("Invalid email or password.");
        }

        var computedHash = _cryptography.DeriveKeyWithDefaults(
            Convert.ToBase64String(clientPasswordHash),
            user.PasswordSalt);

        if (!_cryptography.ConstantTimeEquals(computedHash, user.PasswordHash))
        {
            _logger.LogWarning("Login failed: Invalid password for user: {UserId}", user.Id);

            // Increment failed attempts
            user.FailedLoginAttempts++;
            
            if (user.FailedLoginAttempts >= SecurityConstants.MaxFailedLoginAttempts)
            {
                user.LockoutEnd = DateTime.UtcNow.AddMinutes(SecurityConstants.LockoutDurationMinutes);
                
                await _auditService.LogAsync(new AuditEntry
                {
                    UserId = user.Id,
                    EventType = AuditEventType.UserLockedOut,
                    EntityType = nameof(User),
                    EntityId = user.Id,
                    IpAddress = ipAddress,
                    UserAgent = userAgent,
                    Success = false,
                    Details = new { FailedAttempts = user.FailedLoginAttempts }
                }, cancellationToken);
            }

            _userRepository.Update(user);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await _auditService.LogAsync(new AuditEntry
            {
                UserId = user.Id,
                EventType = AuditEventType.UserLoginFailed,
                EntityType = nameof(User),
                EntityId = user.Id,
                IpAddress = ipAddress,
                UserAgent = userAgent,
                Success = false,
                ErrorMessage = "Invalid password"
            }, cancellationToken);

            return ServiceResult<AuthResponse>.Unauthorized("Invalid email or password.");
        }

        // Check if 2FA is enabled
        if (user.TwoFactorEnabled)
        {
            // If 2FA code is provided, verify it
            if (!string.IsNullOrWhiteSpace(request.TwoFactorCode))
            {
                if (user.TwoFactorSecret == null)
                {
                    _logger.LogError("2FA enabled but secret is null for user: {UserId}", user.Id);
                    return ServiceResult<AuthResponse>.Unauthorized("Two-factor authentication is not properly configured.");
                }

                if (!_twoFactorService.VerifyCode(user.TwoFactorSecret, request.TwoFactorCode))
                {
                    _logger.LogWarning("2FA verification failed for user: {UserId}", user.Id);

                    await _auditService.LogAsync(new AuditEntry
                    {
                        UserId = user.Id,
                        EventType = AuditEventType.TwoFactorFailed,
                        EntityType = nameof(User),
                        EntityId = user.Id,
                        IpAddress = ipAddress,
                        UserAgent = userAgent,
                        Success = false,
                        ErrorMessage = "Invalid 2FA code"
                    }, cancellationToken);

                    return ServiceResult<AuthResponse>.Unauthorized("Invalid two-factor authentication code.");
                }

                _logger.LogInformation("2FA verification successful for user: {UserId}", user.Id);
            }
            else
            {
                // Generate temporary 2FA token
                var twoFactorToken = _twoFactorService.GenerateTwoFactorToken();
                var tokenExpiry = DateTime.UtcNow.AddMinutes(5); // 5-minute expiry

                // Store token in distributed cache
                await _twoFactorTokenStore.StoreTokenAsync(
                    user.Id,
                    twoFactorToken,
                    tokenExpiry,
                    ipAddress,
                    userAgent,
                    request.DeviceIdentifier,
                    request.DeviceName,
                    cancellationToken);

                _logger.LogInformation("2FA required for user: {UserId}, token generated", user.Id);

                // Return special response indicating 2FA is required
                throw new TwoFactorRequiredException(new TwoFactorRequiredResponse
                {
                    UserId = user.Id,
                    TwoFactorToken = twoFactorToken
                });
            }
        }

        // Reset failed attempts on successful login
        if (user.FailedLoginAttempts > 0)
        {
            user.FailedLoginAttempts = 0;
            user.LockoutEnd = null;
            _userRepository.Update(user);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        // Create session
        var (session, refreshToken) = await CreateSessionAsync(
            user, ipAddress, userAgent, request.DeviceIdentifier, cancellationToken);

        await _auditService.LogAsync(new AuditEntry
        {
            UserId = user.Id,
            EventType = AuditEventType.UserLoggedIn,
            EntityType = nameof(User),
            EntityId = user.Id,
            IpAddress = ipAddress,
            UserAgent = userAgent,
            Success = true
        }, cancellationToken);

        _logger.LogInformation("User logged in successfully: {UserId}", user.Id);

        return ServiceResult<AuthResponse>.Success(CreateAuthResponse(user, session.Id, refreshToken));
    }

    public async Task<ServiceResult<AuthResponse>> RefreshTokenAsync(
        string refreshToken,
        string ipAddress,
        CancellationToken cancellationToken = default)
    {
        var tokenHash = _cryptography.HashSha256(refreshToken);
        var session = await _sessionRepository.GetByRefreshTokenHashAsync(tokenHash, cancellationToken);

        if (session == null)
        {
            _logger.LogWarning("Token refresh failed: Invalid or expired refresh token");
            return ServiceResult<AuthResponse>.Unauthorized("Invalid or expired refresh token.");
        }

        var user = await _userRepository.GetByIdAsync(session.UserId, cancellationToken);
        if (user == null)
        {
            return ServiceResult<AuthResponse>.Unauthorized("User not found.");
        }

        // Generate new refresh token
        var newRefreshToken = _cryptography.GenerateSecureToken(64);
        session.RefreshTokenHash = _cryptography.HashSha256(newRefreshToken);
        session.LastActivityAt = DateTime.UtcNow;
        session.IpAddress = ipAddress;

        _sessionRepository.Update(session);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult<AuthResponse>.Success(CreateAuthResponse(user, session.Id, newRefreshToken));
    }

    public async Task<ServiceResult> LogoutAsync(
        Guid userId,
        Guid sessionId,
        string? currentToken,
        CancellationToken cancellationToken = default)
    {
        var session = await _sessionRepository.GetByIdAsync(sessionId, cancellationToken);
        
        if (session == null || session.UserId != userId)
        {
            return ServiceResult.NotFound("Session not found.");
        }

        session.IsRevoked = true;
        session.RevokedAt = DateTime.UtcNow;
        session.RevocationReason = "User logout";

        // Blacklist the current token if provided
        if (!string.IsNullOrEmpty(currentToken))
        {
            await _tokenBlacklistService.BlacklistTokenAsync(
                currentToken,
                session.ExpiresAt,
                cancellationToken);
        }

        _sessionRepository.Update(session);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync(new AuditEntry
        {
            UserId = userId,
            EventType = AuditEventType.UserLoggedOut,
            EntityType = nameof(UserSession),
            EntityId = sessionId,
            Success = true
        }, cancellationToken);

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> LogoutAllSessionsAsync(
        Guid userId,
        Guid? exceptSessionId = null,
        CancellationToken cancellationToken = default)
    {
        // Blacklist all user tokens before revoking sessions
        await _tokenBlacklistService.BlacklistAllUserTokensAsync(userId, cancellationToken);
        
        if (exceptSessionId.HasValue)
        {
            await _sessionRepository.RevokeAllSessionsExceptAsync(
                userId, exceptSessionId.Value, "User requested logout from all devices", cancellationToken);
        }
        else
        {
            await _sessionRepository.RevokeAllSessionsAsync(
                userId, "User requested logout from all devices", cancellationToken);
        }

        await _auditService.LogAsync(new AuditEntry
        {
            UserId = userId,
            EventType = AuditEventType.AllSessionsRevoked,
            EntityType = nameof(User),
            EntityId = userId,
            Success = true
        }, cancellationToken);

        return ServiceResult.Success();
    }

    public async Task<ServiceResult<IEnumerable<SessionInfo>>> GetActiveSessionsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var sessions = await _sessionRepository.GetActiveSessionsAsync(userId, cancellationToken);

        var sessionInfos = sessions.Select(s => new SessionInfo
        {
            Id = s.Id,
            DeviceName = s.DeviceName,
            IpAddress = s.IpAddress,
            CreatedAt = s.CreatedAt,
            LastActivityAt = s.LastActivityAt,
            IsCurrent = false // Will be set by the caller based on current session
        });

        return ServiceResult<IEnumerable<SessionInfo>>.Success(sessionInfos);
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

    private async Task<(UserSession session, string refreshToken)> CreateSessionAsync(
        User user,
        string ipAddress,
        string? userAgent,
        string? deviceIdentifier,
        CancellationToken cancellationToken)
    {
        var refreshToken = _cryptography.GenerateSecureToken(64);
        var refreshTokenHash = _cryptography.HashSha256(refreshToken);

        var session = new UserSession
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            RefreshTokenHash = refreshTokenHash,
            ExpiresAt = DateTime.UtcNow.AddDays(SecurityConstants.RefreshTokenExpiryDays),
            DeviceIdentifier = deviceIdentifier,
            DeviceName = ParseDeviceName(userAgent),
            IpAddress = ipAddress,
            LastActivityAt = DateTime.UtcNow
        };

        await _sessionRepository.AddAsync(session, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return (session, refreshToken);
    }

    private AuthResponse CreateAuthResponse(User user, Guid sessionId, string refreshToken)
    {
        var accessToken = GenerateJwtToken(user, sessionId);
        var accessTokenExpiry = DateTime.UtcNow.AddMinutes(SecurityConstants.AccessTokenExpiryMinutes);
        var refreshTokenExpiry = DateTime.UtcNow.AddDays(SecurityConstants.RefreshTokenExpiryDays);

        return new AuthResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            AccessTokenExpiry = accessTokenExpiry,
            RefreshTokenExpiry = refreshTokenExpiry,
            User = new UserInfo
            {
                Id = user.Id,
                Email = user.Email,
                DisplayName = user.DisplayName,
                EmailVerified = user.EmailVerified,
                TwoFactorEnabled = user.TwoFactorEnabled
            },
            EncryptionKeySalt = Convert.ToBase64String(user.EncryptionKeySalt),
            KeyDerivation = new KeyDerivationParams
            {
                Iterations = user.KeyDerivationIterations,
                MemoryCost = user.KeyDerivationMemoryCost,
                Parallelism = user.KeyDerivationParallelism
            }
        };
    }

    private string GenerateJwtToken(User user, Guid sessionId)
    {
        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.SecretKey));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim("session_id", sessionId.ToString()),
            new Claim("email_verified", user.EmailVerified.ToString().ToLower())
        };

        var token = new JwtSecurityToken(
            issuer: _jwtSettings.Issuer,
            audience: _jwtSettings.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(SecurityConstants.AccessTokenExpiryMinutes),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static Dictionary<string, string[]> ValidateRegistrationRequest(RegisterRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(request.Email))
            errors["Email"] = ["Email is required."];
        else if (!IsValidEmail(request.Email))
            errors["Email"] = ["Invalid email format."];

        if (string.IsNullOrWhiteSpace(request.DisplayName))
            errors["DisplayName"] = ["Display name is required."];
        else if (request.DisplayName.Length > 100)
            errors["DisplayName"] = ["Display name must be 100 characters or less."];

        if (string.IsNullOrWhiteSpace(request.ClientPasswordHash))
            errors["ClientPasswordHash"] = ["Password hash is required."];

        if (string.IsNullOrWhiteSpace(request.EncryptionKeySalt))
            errors["EncryptionKeySalt"] = ["Encryption key salt is required."];

        return errors;
    }

    private static bool IsValidEmail(string email)
    {
        try
        {
            var addr = new System.Net.Mail.MailAddress(email);
            return addr.Address == email;
        }
        catch
        {
            return false;
        }
    }

    private static string? ParseDeviceName(string? userAgent)
    {
        if (string.IsNullOrEmpty(userAgent))
            return null;

        // Simple parsing - in production use a proper user agent parser
        if (userAgent.Contains("Windows"))
            return "Windows Device";
        if (userAgent.Contains("Mac"))
            return "Mac Device";
        if (userAgent.Contains("Linux"))
            return "Linux Device";
        if (userAgent.Contains("iPhone") || userAgent.Contains("iPad"))
            return "iOS Device";
        if (userAgent.Contains("Android"))
            return "Android Device";

        return "Unknown Device";
    }

    public async Task<ServiceResult<TwoFactorSetupResponse>> InitiateTwoFactorSetupAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Initiating 2FA setup for user: {UserId}", userId);

        var user = await _userRepository.GetByIdAsync(userId, cancellationToken);
        if (user == null)
        {
            return ServiceResult<TwoFactorSetupResponse>.NotFound("User not found.");
        }

        if (user.TwoFactorEnabled)
        {
            return ServiceResult<TwoFactorSetupResponse>.Conflict("Two-factor authentication is already enabled.");
        }

        // Generate new secret
        var secret = _twoFactorService.GenerateSecret();
        
        // Store secret temporarily (will be saved when enabled)
        user.TwoFactorSecret = secret;
        _userRepository.Update(user);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Generate setup information
        var setupInfo = _twoFactorService.GenerateSetupInfo(secret, user.Email);

        _logger.LogInformation("2FA setup initiated for user: {UserId}", userId);

        return ServiceResult<TwoFactorSetupResponse>.Success(setupInfo);
    }

    public async Task<ServiceResult> EnableTwoFactorAsync(
        Guid userId,
        EnableTwoFactorRequest request,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Enabling 2FA for user: {UserId}", userId);

        var user = await _userRepository.GetByIdAsync(userId, cancellationToken);
        if (user == null)
        {
            return ServiceResult.NotFound("User not found.");
        }

        if (user.TwoFactorEnabled)
        {
            return ServiceResult.Conflict("Two-factor authentication is already enabled.");
        }

        if (user.TwoFactorSecret == null)
        {
            return ServiceResult.ValidationFailure(
                new Dictionary<string, string[]>
                {
                    ["TwoFactor"] = ["2FA setup not initiated. Please call InitiateTwoFactorSetupAsync first."]
                });
        }

        // Verify the provided code
        if (!_twoFactorService.VerifyCode(user.TwoFactorSecret, request.TotpCode))
        {
            _logger.LogWarning("Invalid TOTP code during 2FA enable for user: {UserId}", userId);

            await _auditService.LogAsync(new AuditEntry
            {
                UserId = userId,
                EventType = AuditEventType.TwoFactorFailed,
                EntityType = nameof(User),
                EntityId = userId,
                Success = false,
                ErrorMessage = "Invalid TOTP code during enable"
            }, cancellationToken);

            return ServiceResult.ValidationFailure(
                new Dictionary<string, string[]>
                {
                    ["TotpCode"] = ["Invalid verification code. Please try again."]
                });
        }

        // Enable 2FA
        user.TwoFactorEnabled = true;
        _userRepository.Update(user);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync(new AuditEntry
        {
            UserId = userId,
            EventType = AuditEventType.TwoFactorEnabled,
            EntityType = nameof(User),
            EntityId = userId,
            Success = true
        }, cancellationToken);

        _logger.LogInformation("2FA enabled successfully for user: {UserId}", userId);

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DisableTwoFactorAsync(
        Guid userId,
        DisableTwoFactorRequest request,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Disabling 2FA for user: {UserId}", userId);

        var user = await _userRepository.GetByIdAsync(userId, cancellationToken);
        if (user == null)
        {
            return ServiceResult.NotFound("User not found.");
        }

        if (!user.TwoFactorEnabled)
        {
            return ServiceResult.Conflict("Two-factor authentication is not enabled.");
        }

        if (user.TwoFactorSecret == null)
        {
            _logger.LogError("2FA enabled but secret is null for user: {UserId}", userId);
            return ServiceResult.BadRequest("Two-factor authentication is not properly configured.");
        }

        // Verify the provided code
        if (!_twoFactorService.VerifyCode(user.TwoFactorSecret, request.TotpCode))
        {
            _logger.LogWarning("Invalid TOTP code during 2FA disable for user: {UserId}", userId);

            await _auditService.LogAsync(new AuditEntry
            {
                UserId = userId,
                EventType = AuditEventType.TwoFactorFailed,
                EntityType = nameof(User),
                EntityId = userId,
                Success = false,
                ErrorMessage = "Invalid TOTP code during disable"
            }, cancellationToken);

            return ServiceResult.ValidationFailure(
                new Dictionary<string, string[]>
                {
                    ["TotpCode"] = ["Invalid verification code. Please try again."]
                });
        }

        // Disable 2FA
        user.TwoFactorEnabled = false;
        user.TwoFactorSecret = null;
        _userRepository.Update(user);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync(new AuditEntry
        {
            UserId = userId,
            EventType = AuditEventType.TwoFactorDisabled,
            EntityType = nameof(User),
            EntityId = userId,
            Success = true
        }, cancellationToken);

        _logger.LogInformation("2FA disabled successfully for user: {UserId}", userId);

        return ServiceResult.Success();
    }

    public async Task<ServiceResult<AuthResponse>> VerifyTwoFactorAsync(
        VerifyTwoFactorRequest request,
        string ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Verifying 2FA code");

        _logger.LogInformation("Verifying 2FA for token: {Token}", request.TwoFactorToken);

        // Retrieve and remove the token data from distributed cache
        var tokenData = await _twoFactorTokenStore.RetrieveAndRemoveTokenAsync(
            request.UserId,
            request.TwoFactorToken,
            cancellationToken);

        if (tokenData == null)
        {
            _logger.LogWarning("Invalid or expired 2FA token for user: {UserId}", request.UserId);
            return ServiceResult<AuthResponse>.Unauthorized("Invalid or expired two-factor token.");
        }

        var userId = request.UserId;
        var sessionIpAddress = tokenData.IpAddress;
        var sessionUserAgent = tokenData.UserAgent;
        var deviceIdentifier = tokenData.DeviceIdentifier;
        var deviceName = tokenData.DeviceName;

        var user = await _userRepository.GetByIdAsync(userId, cancellationToken);
        if (user == null)
        {
            return ServiceResult<AuthResponse>.NotFound("User not found.");
        }

        if (!user.TwoFactorEnabled || user.TwoFactorSecret == null)
        {
            return ServiceResult<AuthResponse>.BadRequest("Two-factor authentication is not enabled.");
        }

        // Verify the TOTP code
        if (!_twoFactorService.VerifyCode(user.TwoFactorSecret, request.TotpCode))
        {
            _logger.LogWarning("Invalid 2FA code for user: {UserId}", userId);

            await _auditService.LogAsync(new AuditEntry
            {
                UserId = userId,
                EventType = AuditEventType.TwoFactorFailed,
                EntityType = nameof(User),
                EntityId = userId,
                IpAddress = sessionIpAddress,
                UserAgent = sessionUserAgent,
                Success = false,
                ErrorMessage = "Invalid TOTP code"
            }, cancellationToken);

            return ServiceResult<AuthResponse>.Unauthorized("Invalid verification code.");
        }

        // Token already removed by RetrieveAndRemoveTokenAsync

        // Reset failed attempts if any
        if (user.FailedLoginAttempts > 0)
        {
            user.FailedLoginAttempts = 0;
            user.LockoutEnd = null;
            _userRepository.Update(user);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        // Create session
        var (session, refreshToken) = await CreateSessionAsync(
            user, sessionIpAddress, sessionUserAgent, deviceIdentifier, cancellationToken);

        await _auditService.LogAsync(new AuditEntry
        {
            UserId = userId,
            EventType = AuditEventType.UserLoggedIn,
            EntityType = nameof(User),
            EntityId = userId,
            IpAddress = sessionIpAddress,
            UserAgent = sessionUserAgent,
            Success = true,
            Details = new { TwoFactorVerified = true }
        }, cancellationToken);

        _logger.LogInformation("2FA verification successful, user logged in: {UserId}", userId);

        return ServiceResult<AuthResponse>.Success(CreateAuthResponse(user, session.Id, refreshToken));
    }

    public async Task<ServiceResult> SendEmailVerificationAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Sending email verification for user: {UserId}", userId);

        var user = await _userRepository.GetByIdAsync(userId, cancellationToken);
        if (user == null)
        {
            return ServiceResult.NotFound("User not found.");
        }

        if (user.EmailVerified)
        {
            return ServiceResult.Conflict("Email is already verified.");
        }

        // Generate verification token (32 bytes = 256 bits)
        var tokenBytes = new byte[32];
        using var rng = System.Security.Cryptography.RandomNumberGenerator.Create();
        rng.GetBytes(tokenBytes);
        var token = Convert.ToBase64String(tokenBytes);

        user.EmailVerificationToken = token;
        user.EmailVerificationTokenExpiry = DateTime.UtcNow.AddHours(24); // 24-hour expiry

        _userRepository.Update(user);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // TODO: Send email with verification link
        // var verificationLink = $"{baseUrl}/verify-email?token={Uri.EscapeDataString(token)}";
        // await _emailService.SendVerificationEmailAsync(user.Email, verificationLink);

        _logger.LogInformation("Email verification token generated for user: {UserId}", userId);

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> VerifyEmailAsync(
        string token,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Verifying email with token");

        if (string.IsNullOrWhiteSpace(token))
        {
            return ServiceResult.ValidationFailure(
                new Dictionary<string, string[]>
                {
                    ["Token"] = ["Verification token is required."]
                });
        }

        var user = await _userRepository.GetByEmailVerificationTokenAsync(token, cancellationToken);
        if (user == null)
        {
            _logger.LogWarning("Invalid email verification token");
            return ServiceResult.Unauthorized("Invalid or expired verification token.");
        }

        if (user.EmailVerificationTokenExpiry == null || DateTime.UtcNow > user.EmailVerificationTokenExpiry)
        {
            _logger.LogWarning("Expired email verification token for user: {UserId}", user.Id);
            return ServiceResult.Unauthorized("Verification token has expired.");
        }

        if (user.EmailVerified)
        {
            return ServiceResult.Conflict("Email is already verified.");
        }

        user.EmailVerified = true;
        user.EmailVerificationToken = null;
        user.EmailVerificationTokenExpiry = null;

        _userRepository.Update(user);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync(new AuditEntry
        {
            UserId = user.Id,
            EventType = AuditEventType.EmailVerified,
            EntityType = nameof(User),
            EntityId = user.Id,
            Success = true
        }, cancellationToken);

        _logger.LogInformation("Email verified successfully for user: {UserId}", user.Id);

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> RequestPasswordResetAsync(
        string email,
        string ipAddress,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Password reset requested for email: {Email}", email);

        var user = await _userRepository.GetByEmailAsync(email, cancellationToken);
        
        // Don't reveal if user exists or not (security best practice)
        if (user == null)
        {
            _logger.LogWarning("Password reset requested for non-existent email: {Email}", email);
            
            await _auditService.LogAsync(new AuditEntry
            {
                UserId = null,
                EventType = AuditEventType.PasswordResetRequested,
                EntityType = nameof(User),
                EntityId = null,
                IpAddress = ipAddress,
                Success = false,
                ErrorMessage = "Email not found",
                Details = new { Email = email }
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
            IpAddress = ipAddress,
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
}
