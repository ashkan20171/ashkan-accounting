using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Workflow;

public sealed class BankAccountingAutomationWorker(IServiceScopeFactory scopeFactory, ILogger<BankAccountingAutomationWorker> logger) : BackgroundService
{
    private readonly string _workerId = $"{Environment.MachineName}-{Guid.NewGuid():N}";
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope=scopeFactory.CreateScope();
                var db=scope.ServiceProvider.GetRequiredService<AccountingDbContext>();
                await TouchHeartbeat(db, stoppingToken);
                await RecoverExpiredLeases(db,stoppingToken);
                var candidate=await db.BankAccountingAutomationJobs.AsNoTracking()
                    .Where(x=>x.Status==BankAccountingJobStatus.Queued && (x.NextAttemptAtUtc==null || x.NextAttemptAtUtc<=DateTime.UtcNow))
                    .OrderBy(x=>x.CreatedAtUtc).Select(x=>x.Id).FirstOrDefaultAsync(stoppingToken);
                if(candidate==Guid.Empty){await Task.Delay(TimeSpan.FromSeconds(3),stoppingToken);continue;}
                var now=DateTime.UtcNow;
                var claimed=await db.BankAccountingAutomationJobs.Where(x=>x.Id==candidate && x.Status==BankAccountingJobStatus.Queued)
                    .ExecuteUpdateAsync(setters=>setters
                        .SetProperty(x=>x.Status,BankAccountingJobStatus.Processing)
                        .SetProperty(x=>x.LeaseOwner,_workerId)
                        .SetProperty(x=>x.LeaseExpiresAtUtc,now.AddMinutes(3))
                        .SetProperty(x=>x.UpdatedAtUtc,now),stoppingToken);
                if(claimed==0)continue;
                using var processScope=scopeFactory.CreateScope();
                var processor=processScope.ServiceProvider.GetRequiredService<IBankAccountingJobProcessor>();
                await processor.ProcessAsync(candidate,_workerId,stoppingToken);
            }
            catch(OperationCanceledException) when(stoppingToken.IsCancellationRequested){break;}
            catch(Exception ex){logger.LogError(ex,"Bank accounting automation worker loop failed.");
                try
                {
                    using var heartbeatScope = scopeFactory.CreateScope();
                    var heartbeatDb = heartbeatScope.ServiceProvider.GetRequiredService<AccountingDbContext>();
                    await TouchHeartbeat(heartbeatDb, CancellationToken.None, ex.Message);
                }
                catch (Exception heartbeatEx) { logger.LogWarning(heartbeatEx, "Could not persist worker heartbeat error."); }
                await Task.Delay(TimeSpan.FromSeconds(5),stoppingToken);}
        }
    }


    private async Task TouchHeartbeat(AccountingDbContext db, CancellationToken ct, string? error = null)
    {
        var row = await db.AutomationWorkerHeartbeats.SingleOrDefaultAsync(x => x.WorkerId == _workerId, ct);
        if (row is null)
        {
            row = new AutomationWorkerHeartbeat { WorkerId = _workerId, HostName = Environment.MachineName };
            db.AutomationWorkerHeartbeats.Add(row);
        }
        row.LastSeenAtUtc = DateTime.UtcNow;
        row.Status = error is null ? "Running" : "Degraded";
        row.LastError = error is null ? null : (error.Length > 1000 ? error[..1000] : error);
        await db.SaveChangesAsync(ct);
    }

    private static async Task RecoverExpiredLeases(AccountingDbContext db,CancellationToken ct)
    {
        var now=DateTime.UtcNow;
        await db.BankAccountingAutomationJobs.Where(x=>x.Status==BankAccountingJobStatus.Processing && x.LeaseExpiresAtUtc<now)
            .ExecuteUpdateAsync(setters=>setters.SetProperty(x=>x.Status,BankAccountingJobStatus.Queued)
                .SetProperty(x=>x.LeaseOwner,(string?)null).SetProperty(x=>x.LeaseExpiresAtUtc,(DateTime?)null)
                .SetProperty(x=>x.NextAttemptAtUtc,now).SetProperty(x=>x.UpdatedAtUtc,now),ct);
    }
}
