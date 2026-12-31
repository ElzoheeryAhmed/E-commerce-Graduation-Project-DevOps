using GraduationProject.Data;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace GraduationProject.HealthChecks;

public class DatabaseHealthCheck : IHealthCheck
{
    private static readonly TimeSpan CacheFor = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(3);

    private readonly IServiceScopeFactory _scopes;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private HealthCheckResult _last;
    private DateTime _expires = DateTime.MinValue;

    public DatabaseHealthCheck(IServiceScopeFactory scopes) => _scopes = scopes;

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            // Query the database at most once per 10 s
            if (DateTime.UtcNow < _expires) return _last;

            _last = await QueryAsync();
            _expires = DateTime.UtcNow.Add(CacheFor);
            return _last;
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task<HealthCheckResult> QueryAsync()
    {
        try
        {
            using var timeout = new CancellationTokenSource(Timeout);
            using var scope = _scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            return await db.Database.CanConnectAsync(timeout.Token)
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy("Database unreachable");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Database check failed", ex);
        }
    }
}