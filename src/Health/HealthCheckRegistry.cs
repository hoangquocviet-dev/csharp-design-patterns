using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace HealthCheckRegistryPattern;

public enum HealthStatus
{
    Healthy,
    Degraded,
    Unhealthy
}

public record HealthReport(HealthStatus Status, IReadOnlyDictionary<string, string> Details);

public sealed class HealthCheckRegistry
{
    private readonly ConcurrentDictionary<string, Func<CancellationToken, Task<(HealthStatus Status, string Message)>>> _checks = new();

    public void Register(string name, Func<CancellationToken, Task<(HealthStatus Status, string Message)>> check)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(check);
        _checks[name] = check;
    }

    public async Task<HealthReport> RunAllAsync(CancellationToken cancellationToken = default)
    {
        if (_checks.IsEmpty)
        {
            return new HealthReport(HealthStatus.Healthy, new Dictionary<string, string>());
        }

        var tasks = _checks.Select(async kvp =>
        {
            try
            {
                var result = await kvp.Value(cancellationToken).ConfigureAwait(false);
                return (Name: kvp.Key, result.Status, result.Message);
            }
            catch (Exception ex)
            {
                return (Name: kvp.Key, Status: HealthStatus.Unhealthy, Message: ex.Message);
            }
        });

        var results = await Task.WhenAll(tasks).ConfigureAwait(false);
        
        var details = results.ToDictionary(r => r.Name, r => r.Message);
        var overallStatus = results.Max(r => r.Status);

        return new HealthReport(overallStatus, details);
    }
}
