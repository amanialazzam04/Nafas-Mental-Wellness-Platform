using Microsoft.EntityFrameworkCore;

namespace Nafas.Data;

// Reconciles authoritative database state with the local provider. No clinical
// completion or financial operation is triggered by this worker.
public sealed class MediaRecoveryWorker : BackgroundService
{
    private readonly IServiceScopeFactory scopes;
    private readonly ILogger<MediaRecoveryWorker> logger;
    public MediaRecoveryWorker(IServiceScopeFactory scopes, ILogger<MediaRecoveryWorker> logger)
    {
        this.scopes=scopes;
        this.logger=logger;
    }
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        bool startup=true;
        while(!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope=scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<MediaRoomOperations>().Recover(startup);
                await scope.ServiceProvider.GetRequiredService<MediaRoomOperations>().ReconcileAttendance();
                if(scope.ServiceProvider.GetRequiredService<MediaAccessGate>().Ready) startup=false;
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Media recovery failed with {FailureType}; retrying.", ex.GetType().Name);
            }
            try { await Task.Delay(TimeSpan.FromSeconds(2),stoppingToken); }
            catch(OperationCanceledException) when(stoppingToken.IsCancellationRequested) { break; }
        }
    }
}
