using Marilog.Application.Services.ApplicationServices.Licensing;
using Marilog.Kernel.Licensing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Marilog.Infrastructure.BackgroundServices;

// Every hour: records that Marilog ran (clock check) and gets the latest license and a new key from the server.
// If the server cannot be reached the saved license stays in use and the next hour tries again.
public sealed class LicenseRefreshJob : BackgroundService
{
    private readonly ILogger<LicenseRefreshJob> _logger;
    private readonly IServiceScopeFactory _scopeFactory;

    public LicenseRefreshJob(ILogger<LicenseRefreshJob> logger, IServiceScopeFactory scopeFactory)
    {
        _logger = logger;
        _scopeFactory = scopeFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (LicenseSwitch.RunWithoutLicense) return;

        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        do
        {
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<LicenseService>().TickAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "License check failed; the saved license stays in use.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}