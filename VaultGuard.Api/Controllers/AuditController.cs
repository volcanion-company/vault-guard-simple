using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Asp.Versioning;
using VaultGuard.Api.Middleware;
using VaultGuard.Domain.Enums;
using VaultGuard.Infrastructure.Repositories;

namespace VaultGuard.Api.Controllers;

/// <summary>
/// Controller for audit log access.
/// </summary>
[Authorize]
[ApiVersion("1.0")]
public class AuditController : BaseController
{
    private readonly IAuditLogRepository _auditRepository;
    private readonly ILogger<AuditController> _logger;

    public AuditController(IAuditLogRepository auditRepository, ILogger<AuditController> logger)
    {
        _auditRepository = auditRepository;
        _logger = logger;
    }

    /// <summary>
    /// Get audit logs for the current user.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<AuditLogDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUserAuditLogs(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        pageSize = Math.Clamp(pageSize, 1, 100);

        var logs = await _auditRepository.GetByUserIdAsync(UserId, page, pageSize, cancellationToken);

        var dtos = logs.Select(l => new AuditLogDto
        {
            Id = l.Id,
            EventType = l.EventType,
            EntityType = l.EntityType,
            EntityId = l.EntityId,
            IpAddress = l.IpAddress,
            Success = l.Success,
            CreatedAt = l.CreatedAt,
            Details = l.Details
        });

        return Ok(dtos);
    }

    /// <summary>
    /// Get recent security events for the current user.
    /// </summary>
    [HttpGet("security")]
    [ProducesResponseType(typeof(IEnumerable<AuditLogDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSecurityEvents(
        [FromQuery] int count = 10,
        CancellationToken cancellationToken = default)
    {
        count = Math.Clamp(count, 1, 50);

        var logs = await _auditRepository.GetRecentSecurityEventsAsync(UserId, count, cancellationToken);

        var dtos = logs.Select(l => new AuditLogDto
        {
            Id = l.Id,
            EventType = l.EventType,
            EntityType = l.EntityType,
            EntityId = l.EntityId,
            IpAddress = l.IpAddress,
            Success = l.Success,
            CreatedAt = l.CreatedAt,
            Details = l.Details
        });

        return Ok(dtos);
    }
}

/// <summary>
/// DTO for audit log entries.
/// </summary>
public record AuditLogDto
{
    public required Guid Id { get; init; }
    public required AuditEventType EventType { get; init; }
    public required string EntityType { get; init; }
    public Guid? EntityId { get; init; }
    public string? IpAddress { get; init; }
    public required bool Success { get; init; }
    public required DateTime CreatedAt { get; init; }
    public string? Details { get; init; }
}
