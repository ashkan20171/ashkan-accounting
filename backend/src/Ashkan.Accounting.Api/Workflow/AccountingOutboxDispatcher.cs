using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Workflow;

public interface IAccountingOutboxHandler
{
    string Name { get; }
    Task HandleAsync(AccountingOutboxMessage message, CancellationToken cancellationToken);
}

public sealed class AuditLogOutboxHandler(ILogger<AuditLogOutboxHandler> logger) : IAccountingOutboxHandler
{
    public string Name => "AuditLog";
    public Task HandleAsync(AccountingOutboxMessage message, CancellationToken cancellationToken)
    {
        logger.LogInformation("Outbox event received: {EventType} {MessageId} {CompanyId}",
            message.EventType, message.Id, message.CompanyId);
        return Task.CompletedTask;
    }
}

public sealed class AccountingOutboxDispatcher(IServiceScopeFactory scopeFactory, ILogger<AccountingOutboxDispatcher> logger) : BackgroundService
{
    private readonly string _workerId = $"outbox-{Environment.MachineName}-{Guid.NewGuid():N}";
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AccountingDbContext>();
                var now = DateTime.UtcNow;
                await db.AccountingOutboxMessages.Where(x => x.Status == OutboxMessageStatus.Processing && x.LeaseExpiresAtUtc < now)
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, OutboxMessageStatus.Pending)
                        .SetProperty(x => x.LeaseOwner, (string?)null).SetProperty(x => x.LeaseExpiresAtUtc, (DateTime?)null)
                        .SetProperty(x => x.NextAttemptAtUtc, now), stoppingToken);

                var candidate = await db.AccountingOutboxMessages.AsNoTracking()
                    .Where(x => (x.Status == OutboxMessageStatus.Pending || x.Status == OutboxMessageStatus.Failed) &&
                        x.AttemptCount < 5 && (x.NextAttemptAtUtc == null || x.NextAttemptAtUtc <= now))
                    .OrderBy(x => x.OccurredAtUtc).Select(x => x.Id).FirstOrDefaultAsync(stoppingToken);
                if (candidate == Guid.Empty) { await Task.Delay(TimeSpan.FromSeconds(4), stoppingToken); continue; }

                var claimed = await db.AccountingOutboxMessages.Where(x => x.Id == candidate &&
                    (x.Status == OutboxMessageStatus.Pending || x.Status == OutboxMessageStatus.Failed) &&
                    x.AttemptCount < 5 && (x.NextAttemptAtUtc == null || x.NextAttemptAtUtc <= now))
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, OutboxMessageStatus.Processing)
                        .SetProperty(x => x.LeaseOwner, _workerId)
                        .SetProperty(x => x.LeaseExpiresAtUtc, now.AddMinutes(2))
                        .SetProperty(x => x.AttemptCount, x => x.AttemptCount + 1), stoppingToken);
                if (claimed == 0) continue;

                var message = await db.AccountingOutboxMessages.AsNoTracking()
                    .SingleAsync(x => x.Id == candidate, stoppingToken);
                var attemptNumber = message.AttemptCount;
                try
                {
                    var handlers = scope.ServiceProvider.GetRequiredService<IEnumerable<IAccountingOutboxHandler>>();
                    foreach (var handler in handlers)
                    {
                        await handler.HandleAsync(message, stoppingToken);
                        db.AccountingOutboxDeliveryAttempts.Add(new AccountingOutboxDeliveryAttempt {
                            OutboxMessageId = message.Id, AttemptNumber = attemptNumber, HandlerName = handler.Name, Succeeded = true
                        });
                    }
                    await db.SaveChangesAsync(stoppingToken);
                    await db.AccountingOutboxMessages.Where(x => x.Id == candidate && x.LeaseOwner == _workerId)
                        .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, OutboxMessageStatus.Dispatched)
                            .SetProperty(x => x.DispatchedAtUtc, DateTime.UtcNow)
                            .SetProperty(x => x.LastError, (string?)null)
                            .SetProperty(x => x.LeaseOwner, (string?)null)
                            .SetProperty(x => x.LeaseExpiresAtUtc, (DateTime?)null), stoppingToken);
                }
                catch (Exception ex)
                {
                    var error = ex.Message.Length > 1000 ? ex.Message[..1000] : ex.Message;
                    db.AccountingOutboxDeliveryAttempts.Add(new AccountingOutboxDeliveryAttempt {
                        OutboxMessageId = message.Id, AttemptNumber = attemptNumber, HandlerName = "Dispatcher",
                        Succeeded = false, ErrorMessage = error
                    });
                    var terminal = attemptNumber >= 5;
                    var isRateLimited = ex is Ashkan.Accounting.Api.Workflow.EmailRateLimitExceededException;
                    var retryDelay = isRateLimited ? TimeSpan.FromSeconds(65) :
                        TimeSpan.FromSeconds(Math.Min(3600, Math.Pow(2, attemptNumber) * 5));
                    var retryAt = DateTime.UtcNow.Add(retryDelay);
                    await db.SaveChangesAsync(stoppingToken);
                    await db.AccountingOutboxMessages.Where(x => x.Id == candidate && x.LeaseOwner == _workerId)
                        .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, terminal ? OutboxMessageStatus.DeadLettered : OutboxMessageStatus.Failed)
                            .SetProperty(x => x.LastError, error)
                            .SetProperty(x => x.NextAttemptAtUtc, retryAt)
                            .SetProperty(x => x.LeaseOwner, (string?)null)
                            .SetProperty(x => x.LeaseExpiresAtUtc, (DateTime?)null), stoppingToken);
                    logger.LogWarning(ex, "Outbox dispatch failed for {MessageId}", message.Id);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogError(ex, "Outbox dispatcher loop failed."); await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken); }
        }
    }
}
