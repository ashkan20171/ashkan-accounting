using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Workflow;

public sealed class WorkflowSlaMonitor(IServiceScopeFactory scopeFactory, ILogger<WorkflowSlaMonitor> logger,
    IConfiguration configuration) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var intervalMinutes = Math.Clamp(configuration.GetValue<int?>("WorkflowSla:ScanIntervalMinutes") ?? 5, 1, 60);
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(intervalMinutes));
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await Scan(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogError(ex, "Workflow SLA scan failed."); }
            try { await timer.WaitForNextTickAsync(stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }

    private async Task Scan(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountingDbContext>();
        var now = DateTime.UtcNow;
        var pending = await db.WorkflowApprovalSteps.Include(x => x.Approval)
            .Where(x => x.Status == ApprovalStepStatus.Pending && x.DueAtUtc != null &&
                (x.EscalatedAtUtc == null || x.SlaWarningSentAtUtc == null)).ToListAsync(ct);
        foreach (var step in pending)
        {
            var approval = step.Approval;
            var policy = await db.WorkflowPolicies.AsNoTracking()
                .SingleOrDefaultAsync(x => x.CompanyId == approval.CompanyId && x.DocumentType == approval.DocumentType, ct);
            var warningLead = TimeSpan.FromHours(policy?.WarningLeadHours ?? 4);
            var escalationRole = policy?.EscalationRole ?? "CompanyAdmin";
            if (step.SlaWarningSentAtUtc == null && step.DueAtUtc!.Value > now && step.DueAtUtc.Value <= now.Add(warningLead))
            {
                await Notify(db, approval.CompanyId, step.RequiredRole, "Approval due soon",
                    $"{approval.DocumentTitle} is approaching its approval deadline.", approval.Id, ct);
                step.SlaWarningSentAtUtc = now;
                db.WorkflowAuditEvents.Add(new WorkflowAuditEvent { CompanyId = approval.CompanyId, ApprovalId = approval.Id,
                    EventType = "SlaWarning", Details = $"Warning sent for step {step.Sequence}.", ActorUserId = Guid.Empty });
            }
            if (step.EscalatedAtUtc == null && step.DueAtUtc!.Value <= now)
            {
                await Notify(db, approval.CompanyId, escalationRole, "Approval SLA breached",
                    $"{approval.DocumentTitle} is overdue and requires escalation review.", approval.Id, ct);
                step.EscalatedAtUtc = now; step.EscalationLevel = 1;
                db.WorkflowAuditEvents.Add(new WorkflowAuditEvent { CompanyId = approval.CompanyId, ApprovalId = approval.Id,
                    EventType = "SlaEscalated", Details = $"Step {step.Sequence} exceeded its deadline; notified {escalationRole}.", ActorUserId = Guid.Empty });
            }
        }
        if (db.ChangeTracker.HasChanges()) await db.SaveChangesAsync(ct);
    }

    private static async Task Notify(AccountingDbContext db, Guid companyId, string role, string title, string message, Guid approvalId, CancellationToken ct)
    {
        var users = await db.CompanyMemberships.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsActive && x.Role == role)
            .Select(x => x.UserId).Distinct().ToListAsync(ct);
        foreach (var userId in users)
            db.InAppNotifications.Add(new InAppNotification { CompanyId = companyId, UserId = userId,
                Category = "sla", Title = title, Message = message, ResourceType = "workflow", ResourceId = approvalId });
    }
}
