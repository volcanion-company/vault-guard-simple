using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace VaultGuard.Api.Controllers;

/// <summary>
/// Base controller with common functionality.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public abstract class BaseController : ControllerBase
{
    /// <summary>
    /// Gets the current authenticated user's ID.
    /// </summary>
    protected Guid UserId
    {
        get
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            {
                throw new UnauthorizedAccessException("User ID not found in token.");
            }
            return userId;
        }
    }

    /// <summary>
    /// Gets the current session ID from the token.
    /// </summary>
    protected Guid SessionId
    {
        get
        {
            var sessionIdClaim = User.FindFirstValue("session_id");
            if (string.IsNullOrEmpty(sessionIdClaim) || !Guid.TryParse(sessionIdClaim, out var sessionId))
            {
                throw new UnauthorizedAccessException("Session ID not found in token.");
            }
            return sessionId;
        }
    }

    /// <summary>
    /// Gets the current JWT token from the Authorization header.
    /// </summary>
    protected string? CurrentToken
    {
        get
        {
            var authHeader = HttpContext.Request.Headers["Authorization"].ToString();
            if (string.IsNullOrEmpty(authHeader) || !authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
            return authHeader.Substring("Bearer ".Length).Trim();
        }
    }

    /// <summary>
    /// Gets the client's IP address.
    /// </summary>
    protected string ClientIpAddress => 
        HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    /// <summary>
    /// Gets the client's User-Agent header.
    /// </summary>
    protected string? UserAgent => 
        HttpContext.Request.Headers.UserAgent.FirstOrDefault();
}
