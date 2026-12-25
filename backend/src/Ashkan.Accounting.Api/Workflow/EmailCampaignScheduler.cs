using System.Text.Json;
using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Workflow;

public sealed class EmailCampaignScheduler(IServiceScopeFactory scopeFactory, ILogger<EmailCampaignScheduler> logger) : BackgroundService
{
    private readonly string _workerId = $"campaign-{Environment.MachineName}-{Guid.NewGuid():N}";
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AccountingDbContext>();
                var now = DateTime.UtcNow;

                // Recover a campaign whose worker crashed after claiming it but before committing queue rows.
                await db.EmailCampaigns.Where(x => x.Status == EmailCampaignStatus.Processing &&
                    x.LeaseExpiresAtUtc < now && x.DispatchAttemptCount < 5)
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, EmailCampaignStatus.Scheduled)
                        .SetProperty(x => x.LeaseOwner, (string?)null)
                        .SetProperty(x => x.LeaseExpiresAtUtc, (DateTime?)null), stoppingToken);

                var candidate = await db.EmailCampaigns.AsNoTracking()
                    .Where(x => x.Status == EmailCampaignStatus.Scheduled && x.ScheduledAtUtc <= now &&
                        x.DispatchAttemptCount < 5)
                    .OrderBy(x => x.ScheduledAtUtc).Select(x => x.Id).FirstOrDefaultAsync(stoppingToken);
                if (candidate == Guid.Empty)
                {
                    await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                    continue;
                }

                var claimed = await db.EmailCampaigns.Where(x => x.Id == candidate &&
                    x.Status == EmailCampaignStatus.Scheduled && x.DispatchAttemptCount < 5)
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, EmailCampaignStatus.Processing)
                        .SetProperty(x => x.LeaseOwner, _workerId)
                        .SetProperty(x => x.LeaseExpiresAtUtc, now.AddMinutes(3))
                        .SetProperty(x => x.DispatchAttemptCount, x => x.DispatchAttemptCount + 1), stoppingToken);
                if (claimed == 0) continue;

                await using var tx = await db.Database.BeginTransactionAsync(stoppingToken);
                var campaign = await db.EmailCampaigns.SingleAsync(x => x.Id == candidate &&
                    x.Status == EmailCampaignStatus.Processing && x.LeaseOwner == _workerId, stoppingToken);

                var recipients = await db.CompanyMemberships.Where(m => m.CompanyId == campaign.CompanyId &&
                    m.IsActive && m.User.IsActive && m.User.Email != null &&
                    db.NotificationPreferences.Any(p => p.CompanyId == campaign.CompanyId && p.UserId == m.UserId &&
                        p.Channel == "Email" && p.IsEnabled) &&
                    !db.EmailSuppressions.Any(s => s.CompanyId == campaign.CompanyId &&
                        s.Email == m.User.Email!.ToLower()))
                    .OrderBy(m => m.UserId).Select(m => new { m.UserId, m.User.Email, m.User.DisplayName })
                    .Take(501).ToListAsync(stoppingToken);

                if (recipients.Count > 500)
                {
                    campaign.Status = EmailCampaignStatus.Failed;
                    campaign.LastError = "Audience exceeded the 500-recipient safety limit at dispatch time.";
                    campaign.LeaseOwner = null; campaign.LeaseExpiresAtUtc = null;
                    await db.SaveChangesAsync(stoppingToken);
                    await tx.CommitAsync(stoppingToken);
                    continue;
                }

                var companyName = await db.Companies.Where(x => x.Id == campaign.CompanyId)
                    .Select(x => x.Name).SingleAsync(stoppingToken);
                foreach (var recipient in recipients)
                {
                    var alreadyQueued = await db.EmailCampaignRecipients.AnyAsync(x =>
                        x.CampaignId == campaign.Id && x.UserId == recipient.UserId, stoppingToken);
                    if (alreadyQueued) continue;

                    var outboxId = Guid.NewGuid();
                    var payload = JsonSerializer.Serialize(new {
                        recipient = recipient.Email, title = campaign.Subject, message = campaign.Message,
                        language = campaign.Language, templateKey = campaign.TemplateKey,
                        displayName = recipient.DisplayName, companyName,
                        campaignId = campaign.Id, campaignRecipientId = Guid.Empty
                    });
                    var outbox = new AccountingOutboxMessage {
                        Id = outboxId, CompanyId = campaign.CompanyId, EventType = "EmailNotificationRequested",
                        AggregateId = campaign.Id, PayloadJson = payload
                    };
                    var audit = new EmailCampaignRecipient {
                        CompanyId = campaign.CompanyId, CampaignId = campaign.Id, UserId = recipient.UserId,
                        OutboxMessageId = outboxId, Email = recipient.Email!, Status = "Queued"
                    };
                    var correctedPayload = JsonSerializer.Serialize(new {
                        recipient = recipient.Email, title = campaign.Subject, message = campaign.Message,
                        language = campaign.Language, templateKey = campaign.TemplateKey,
                        displayName = recipient.DisplayName, companyName,
                        campaignId = campaign.Id, campaignRecipientId = audit.Id
                    });
                    outbox.PayloadJson = correctedPayload;
                    db.AccountingOutboxMessages.Add(outbox);
                    db.EmailCampaignRecipients.Add(audit);
                }
                campaign.RecipientCount = recipients.Count;
                campaign.QueuedAtUtc = DateTime.UtcNow;
                campaign.Status = EmailCampaignStatus.Queued;
                campaign.LeaseOwner = null; campaign.LeaseExpiresAtUtc = null;
                await db.SaveChangesAsync(stoppingToken);
                await tx.CommitAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex)
            {
                logger.LogError(ex, "Email campaign scheduler loop failed.");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }
}
