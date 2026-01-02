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
/// Service for managing user sessions and refresh tokens.
/// </summary>
public class SessionService : ISessionService
{
    private readonly IUserRepository _userRepository;
    private readonly IUserSessionRepository _sessionRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICryptographyService _cryptography;
    private readonly IAuditService _auditService;
    private readonly ITokenBlacklistService _tokenBlacklistService;
    private readonly JwtSettings _jwtSettings;
    private readonly ILogger<SessionService> _logger;

    public SessionService(
        IUserRepository userRepository,
        IUserSessionRepository sessionRepository,
        IUnitOfWork unitOfWork,
        ICryptographyService cryptography,
        IAuditService auditService,
        ITokenBlacklistService tokenBlacklistService,
        IOptions<JwtSettings> jwtSettings,
        ILogger<SessionService> logger)
    {
        _userRepository = userRepository;
        _sessionRepository = sessionRepository;
        _unitOfWork = unitOfWork;
        _cryptography = cryptography;
        _auditService = auditService;
        _tokenBlacklistService = tokenBlacklistService;
        _jwtSettings = jwtSettings.Value;
        _logger = logger;
    }

    public async Task<ServiceResult<AuthResponse>> RefreshTokenAsync(
        RefreshTokenRequest request,
        string ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default)
    {
        var tokenHash = _cryptography.HashSha256(request.RefreshToken);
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
}
