using System.Text.Json;
using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Workflow;

public sealed class AccountingAutomationScheduler(IServiceScopeFactory scopeFactory, ILogger<AccountingAutomationScheduler> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AccountingDbContext>();
                var now = DateTime.UtcNow;
                var due = await db.AccountingScheduledAutomations.Where(x => x.IsEnabled && x.NextRunAtUtc <= now)
                    .OrderBy(x => x.NextRunAtUtc).Take(50).ToListAsync(stoppingToken);
                foreach (var schedule in due)
                {
                    if (!TimeSpan.TryParse(schedule.CronExpression, out var interval) || interval < TimeSpan.FromMinutes(1))
                    {
                        schedule.IsEnabled = false;
                        continue;
                    }
                    var key = $"schedule:{schedule.Id:N}:{schedule.NextRunAtUtc:yyyyMMddHHmmss}";
                    db.AccountingOutboxMessages.Add(new AccountingOutboxMessage {
                        CompanyId = schedule.CompanyId, EventType = schedule.EventType, AggregateId = schedule.Id,
                        PayloadJson = schedule.PayloadJson
                    });
                    schedule.LastRunAtUtc = now;
                    schedule.RunCount++;
                    schedule.NextRunAtUtc = schedule.NextRunAtUtc.Add(interval);
                    if (schedule.NextRunAtUtc <= now) schedule.NextRunAtUtc = now.Add(interval);
                }
                if (due.Count > 0) await db.SaveChangesAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogError(ex, "Automation scheduler loop failed."); }
            await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);
        }
    }
}
