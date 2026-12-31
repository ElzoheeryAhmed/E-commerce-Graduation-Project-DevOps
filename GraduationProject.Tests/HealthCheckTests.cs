using GraduationProject.Data;
using GraduationProject.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Moq;
using Xunit;

namespace GraduationProject.Tests;

public class HealthCheckTests
{
    [Fact]
    public async Task Healthy_when_database_is_reachable()
    {
        using var services = new ServiceCollection()
            .AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase("health"))
            .BuildServiceProvider();
        var check = new DatabaseHealthCheck(services.GetRequiredService<IServiceScopeFactory>());

        var result = await check.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(HealthStatus.Healthy, result.Status);
    }

    [Fact]
    public async Task Unhealthy_result_is_cached()
    {
        var scopes = new Mock<IServiceScopeFactory>();
        scopes.Setup(s => s.CreateScope()).Throws(new Exception("down"));
        var check = new DatabaseHealthCheck(scopes.Object);

        var first = await check.CheckHealthAsync(new HealthCheckContext());
        await check.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(HealthStatus.Unhealthy, first.Status);
        scopes.Verify(s => s.CreateScope(), Times.Once);
    }
}