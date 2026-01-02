using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace VaultGuard.Api.Observability;

/// <summary>
/// Custom metrics for VaultGuard application.
/// </summary>
public class VaultGuardMetrics
{
    public const string MeterName = "VaultGuard";

    private readonly Counter<long> _authAttempts;
    private readonly Counter<long> _authFailures;
    private readonly Counter<long> _vaultOperations;
    private readonly Histogram<double> _requestDuration;
    private readonly UpDownCounter<long> _activeSessions;

    public VaultGuardMetrics(IMeterFactory meterFactory)
    {
        var meter = meterFactory.Create(MeterName);

        _authAttempts = meter.CreateCounter<long>(
            "vaultguard.auth.attempts",
            unit: "{attempt}",
            description: "Total number of authentication attempts");

        _authFailures = meter.CreateCounter<long>(
            "vaultguard.auth.failures",
            unit: "{failure}",
            description: "Total number of failed authentication attempts");

        _vaultOperations = meter.CreateCounter<long>(
            "vaultguard.vault.operations",
            unit: "{operation}",
            description: "Total number of vault operations");

        _requestDuration = meter.CreateHistogram<double>(
            "vaultguard.request.duration",
            unit: "ms",
            description: "Request duration in milliseconds");

        _activeSessions = meter.CreateUpDownCounter<long>(
            "vaultguard.sessions.active",
            unit: "{session}",
            description: "Number of active sessions");
    }

    public void RecordAuthAttempt(bool success, string authType)
    {
        _authAttempts.Add(1, 
            new KeyValuePair<string, object?>("success", success),
            new KeyValuePair<string, object?>("auth_type", authType));

        if (!success)
        {
            _authFailures.Add(1, 
                new KeyValuePair<string, object?>("auth_type", authType));
        }
    }

    public void RecordVaultOperation(string operationType, string itemType)
    {
        _vaultOperations.Add(1,
            new KeyValuePair<string, object?>("operation_type", operationType),
            new KeyValuePair<string, object?>("item_type", itemType));
    }

    public void RecordRequestDuration(double durationMs, string endpoint, int statusCode)
    {
        _requestDuration.Record(durationMs,
            new KeyValuePair<string, object?>("endpoint", endpoint),
            new KeyValuePair<string, object?>("status_code", statusCode));
    }

    public void SessionCreated()
    {
        _activeSessions.Add(1);
    }

    public void SessionDestroyed()
    {
        _activeSessions.Add(-1);
    }
}

/// <summary>
/// OpenTelemetry Activity Source for distributed tracing.
/// </summary>
public static class VaultGuardActivitySource
{
    public const string Name = "VaultGuard";
    public static readonly ActivitySource Instance = new(Name, "1.0.0");

    public static Activity? StartActivity(string name, ActivityKind kind = ActivityKind.Internal)
    {
        return Instance.StartActivity(name, kind);
    }
}
