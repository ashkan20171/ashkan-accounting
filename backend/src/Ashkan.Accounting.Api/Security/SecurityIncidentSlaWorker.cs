using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Ashkan.Accounting.Api.Identity;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Security;

public sealed class SecurityIncidentSlaWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<SecurityIncidentSlaWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await ProcessCycle(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogError(ex, "Security incident SLA cycle failed."); }
            try { await Task.Delay(Interval, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }

    private async Task ProcessCycle(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountingDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        // SQL Server application lock prevents duplicate SLA cycles across API replicas.
        await db.Database.ExecuteSqlRawAsync(@"
DECLARE @lockResult int;
EXEC @lockResult = sys.sp_getapplock
    @Resource = N'AshkanAccounting:SecurityIncidentSlaWorker',
    @LockMode = 'Exclusive',
    @LockOwner = 'Transaction',
    @LockTimeout = 0;
IF @lockResult < 0
    THROW 51063, 'Another SLA worker instance owns the processing lock.', 1;", ct);

        var now = DateTime.UtcNow;
        var policies = await db.SecurityIncidentSlaPolicies.AsNoTracking().ToListAsync(ct);
        var policyMap = policies.ToDictionary(x => x.CompanyId);
        var incidents = await db.SecurityIncidents
            .Where(x => x.Status != "Resolved" && x.DueAtUtc != null)
            .OrderBy(x => x.DueAtUtc).Take(500).ToListAsync(ct);

        foreach (var incident in incidents)
        {
            if (!policyMap.TryGetValue(incident.CompanyId, out var policy))
                policy = new SecurityIncidentSlaPolicy { CompanyId = incident.CompanyId };
            var due = incident.DueAtUtc!.Value;
            var warningAt = due.AddHours(-Math.Clamp(policy.WarningLeadHours, 0, 168));
            var overdueEscalationAt = due.AddHours(Math.Clamp(policy.EscalateAfterOverdueHours, 0, 720));
            var warning = now >= warningAt && now < due;
            var overdue = now >= due;
            if (!warning && !overdue) continue;

            var alertType = overdue ? "Overdue" : "DueSoon";
            var title = overdue ? "Security incident SLA overdue" : "Security incident SLA approaching";
            var exists = await db.InAppNotifications.AnyAsync(x =>
                x.CompanyId == incident.CompanyId && x.ResourceType == "SecurityIncidentSla" &&
                x.ResourceId == incident.Id && x.Title == title, ct);
            if (exists) continue;

            if (overdue && policy.AutoEscalateSeverity && now >= overdueEscalationAt)
                incident.Severity = incident.Severity switch
                {
                    "Low" => "Medium", "Medium" => "High", "High" => "Critical", _ => "Critical"
                };

            var admins = policy.NotifyCompanyAdmins
                ? await db.CompanyMemberships.AsNoTracking()
                    .Where(x => x.CompanyId == incident.CompanyId && x.IsActive &&
                        x.Company.IsActive && x.Role == "CompanyAdmin")
                    .Select(x => x.UserId).Distinct().ToListAsync(ct)
                : new List<Guid>();

            foreach (var userId in admins)
                db.InAppNotifications.Add(new InAppNotification
                {
                    CompanyId = incident.CompanyId, UserId = userId, Category = "security",
                    Title = title,
                    Message = overdue
                        ? $"Incident '{incident.Title}' passed its SLA due date ({due:u})."
                        : $"Incident '{incident.Title}' is approaching its SLA due date ({due:u}).",
                    ResourceType = "SecurityIncidentSla", ResourceId = incident.Id
                });

            db.SecurityOperationsEvents.Add(new SecurityOperationsEvent
            {
                CompanyId = incident.CompanyId, OccurredAtUtc = now, Category = "IncidentSla",
                EventType = overdue ? "IncidentSlaOverdue" : "IncidentSlaWarning",
                Severity = overdue ? "High" : "Medium", Outcome = "Alerted",
                Details = $"SLA {alertType} alert generated for incident {incident.Id}."
            });
            incident.UpdatedAtUtc = now;
            await db.SaveChangesAsync(ct);
        }
        await transaction.CommitAsync(ct);
    }
}
