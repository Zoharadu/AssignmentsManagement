using Assignments.Api.Options;
using Assignments.Core.Interfaces;
using Microsoft.Extensions.Options;

namespace Assignments.Api.BackgroundServices;

public sealed class AssignmentArchiveWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<ArchiveSettings> archiveOptions,
    TimeProvider timeProvider,
    ILogger<AssignmentArchiveWorker> logger) : BackgroundService
{
    private readonly ArchiveSettings _settings = archiveOptions.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_settings.Enabled)
        {
            logger.LogInformation("Automatic assignment archiving is disabled by configuration.");
            return;
        }

        logger.LogInformation(
            "Automatic assignment archiving started with a check interval of " +
            "{CheckIntervalMinutes} minutes.",
            _settings.CheckIntervalMinutes);

        try
        {
            await RunArchiveAsync(stoppingToken);

            using var timer = new PeriodicTimer(
                TimeSpan.FromMinutes(_settings.CheckIntervalMinutes),
                timeProvider);

            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await RunArchiveAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Expected during graceful application shutdown.
        }
        finally
        {
            logger.LogInformation("Automatic assignment archiving stopped.");
        }
    }

    private async Task RunArchiveAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var archiveService = scope.ServiceProvider.GetRequiredService<IArchiveService>();

            var archivedCount = await archiveService.ArchiveEligibleAsync(stoppingToken);

            logger.LogInformation(
                "Automatic assignment archiving completed. ArchivedCount: {ArchivedCount}.",
                archivedCount);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Automatic assignment archiving failed.");
        }
    }
}
