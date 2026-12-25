using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Ashkan.Accounting.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/companies/{companyId:guid}/workflows")]
public sealed class WorkflowApprovalsController(AccountingDbContext db) : ControllerBase
{
    private async Task<(bool Allowed, Guid UserId)> Access(Guid companyId, CancellationToken ct)
    {
        if (!CompanyAccess.TryGetUserId(User, out var userId)) return (false, Guid.Empty);
        return (await CompanyAccess.IsMemberAsync(db, userId, companyId, ct), userId);
    }

    public sealed record SubmitRequest(string DocumentType, Guid DocumentId, string DocumentTitle, string[]? ApprovalRoles);
    public sealed record DecisionRequest(string? Comment);
    public sealed record PolicyRequest(string DocumentType, string[] ApprovalRoles, bool IsEnabled = true,
        int StepSlaHours = 24, int WarningLeadHours = 4, string EscalationRole = "CompanyAdmin");

    private async Task NotifyRole(Guid companyId, string role, string title, string message, string resourceType, Guid resourceId, CancellationToken ct)
    {
        var recipients = await db.CompanyMemberships.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsActive && x.Role == role)
            .Select(x => x.UserId).Distinct().ToListAsync(ct);
        foreach (var userId in recipients)
            db.InAppNotifications.Add(new InAppNotification { CompanyId = companyId, UserId = userId, Title = title,
                Message = message, ResourceType = resourceType, ResourceId = resourceId });
    }

    private void Audit(Guid companyId, Guid approvalId, Guid actorId, string eventType, string details)
    {
        db.WorkflowAuditEvents.Add(new WorkflowAuditEvent { CompanyId = companyId, ApprovalId = approvalId,
            ActorUserId = actorId, EventType = eventType, Details = details });
    }

    [HttpGet("notifications")]
    public async Task<IActionResult> Notifications(Guid companyId, [FromQuery] bool unreadOnly = false, CancellationToken ct = default)
    {
        var access = await Access(companyId, ct); if (!access.Allowed) return NotFound();
        var query = db.InAppNotifications.AsNoTracking().Where(x => x.CompanyId == companyId && x.UserId == access.UserId);
        if (unreadOnly) query = query.Where(x => x.ReadAtUtc == null);
        return Ok(await query.OrderByDescending(x => x.CreatedAtUtc).Take(100)
            .Select(x => new { x.Id, x.Title, x.Message, x.Category, x.ResourceType, x.ResourceId, x.CreatedAtUtc, x.ReadAtUtc }).ToListAsync(ct));
    }

    [HttpPost("notifications/{notificationId:guid}/read")]
    public async Task<IActionResult> MarkNotificationRead(Guid companyId, Guid notificationId, CancellationToken ct)
    {
        var access = await Access(companyId, ct); if (!access.Allowed) return NotFound();
        var item = await db.InAppNotifications.SingleOrDefaultAsync(x => x.Id == notificationId && x.CompanyId == companyId && x.UserId == access.UserId, ct);
        if (item is null) return NotFound();
        item.ReadAtUtc ??= DateTime.UtcNow; await db.SaveChangesAsync(ct); return NoContent();
    }

    [HttpGet("policies")]
    public async Task<IActionResult> Policies(Guid companyId, CancellationToken ct)
    {
        var access = await Access(companyId, ct); if (!access.Allowed) return NotFound();
        return Ok(await db.WorkflowPolicies.AsNoTracking().Where(x => x.CompanyId == companyId)
            .OrderBy(x => x.DocumentType).Select(x => new { x.Id, x.DocumentType, ApprovalRoles = x.ApprovalRolesJson, x.IsEnabled, x.StepSlaHours, x.WarningLeadHours, x.EscalationRole, x.UpdatedAtUtc }).ToListAsync(ct));
    }

    [HttpPut("policies")]
    public async Task<IActionResult> SavePolicy(Guid companyId, PolicyRequest request, CancellationToken ct)
    {
        var access = await Access(companyId, ct); if (!access.Allowed) return NotFound();
        if (!await CompanyAccess.IsCompanyAdminAsync(db, access.UserId, companyId, ct)) return Forbid();
        var type = request.DocumentType?.Trim().ToLowerInvariant();
        if (type is null || !new[] { "journal", "invoice", "payment", "payroll", "budget" }.Contains(type))
            return BadRequest(new { message = "Unsupported document type." });
        var roles = request.ApprovalRoles?.Select(x => x?.Trim()).ToArray() ?? Array.Empty<string?>();
        if (roles.Length is < 1 or > 5 || roles.Any(x => x is not ("CompanyAdmin" or "Owner" or "Accountant")) || roles.Distinct().Count() != roles.Length)
            return BadRequest(new { message = "Select one to five valid approval roles." });
        var policy = await db.WorkflowPolicies.SingleOrDefaultAsync(x => x.CompanyId == companyId && x.DocumentType == type, ct);
        if (policy is null) { policy = new WorkflowPolicy { CompanyId = companyId, DocumentType = type }; db.WorkflowPolicies.Add(policy); }
        policy.ApprovalRolesJson = JsonSerializer.Serialize(roles);
        if (request.StepSlaHours is < 1 or > 720 || request.WarningLeadHours < 0 || request.WarningLeadHours >= request.StepSlaHours)
            return BadRequest(new { message = "SLA must be 1..720 hours; warning lead must be non-negative and shorter than SLA." });
        if (request.EscalationRole is not ("CompanyAdmin" or "Owner"))
            return BadRequest(new { message = "Escalation role must be CompanyAdmin or Owner." });
        policy.IsEnabled = request.IsEnabled; policy.StepSlaHours = request.StepSlaHours;
        policy.WarningLeadHours = request.WarningLeadHours; policy.EscalationRole = request.EscalationRole;
        policy.UpdatedAtUtc = DateTime.UtcNow; policy.UpdatedByUserId = access.UserId;
        await db.SaveChangesAsync(ct); return Ok(new { policy.Id, policy.DocumentType, policy.IsEnabled, policy.UpdatedAtUtc });
    }

    [HttpGet("audit")]
    public async Task<IActionResult> AuditTrail(Guid companyId, [FromQuery] Guid? approvalId, CancellationToken ct)
    {
        var access = await Access(companyId, ct); if (!access.Allowed) return NotFound();
        var query = db.WorkflowAuditEvents.AsNoTracking().Where(x => x.CompanyId == companyId);
        if (approvalId.HasValue) query = query.Where(x => x.ApprovalId == approvalId.Value);
        return Ok(await query.OrderByDescending(x => x.OccurredAtUtc).Take(500)
            .Select(x => new { x.Id, x.ApprovalId, x.EventType, x.Details, x.ActorUserId, x.OccurredAtUtc }).ToListAsync(ct));
    }

    [HttpGet("inbox")]
    public async Task<IActionResult> Inbox(Guid companyId, CancellationToken ct)
    {
        var access = await Access(companyId, ct); if (!access.Allowed) return NotFound();
        var roles = await db.CompanyMemberships.AsNoTracking().Where(x => x.CompanyId == companyId && x.UserId == access.UserId && x.IsActive).Select(x => x.Role).ToListAsync(ct);
        var rows = await db.WorkflowApprovals.AsNoTracking().Include(x => x.Steps)
            .Where(x => x.CompanyId == companyId && x.Status == ApprovalStatus.Pending)
            .OrderByDescending(x => x.SubmittedAtUtc).ToListAsync(ct);
        return Ok(rows.Select(x => new { x.Id, x.DocumentType, x.DocumentId, x.DocumentTitle, x.Status, x.SubmittedAtUtc,
            CurrentStep = x.Steps.OrderBy(s => s.Sequence).Where(s => s.Status == ApprovalStepStatus.Pending)
                .Select(s => new { s.Id, s.Sequence, s.RequiredRole, s.DueAtUtc, s.EscalatedAtUtc, s.EscalationLevel }).FirstOrDefault(),
            CanDecide = x.Steps.Any(s => s.Status == ApprovalStepStatus.Pending && roles.Contains(s.RequiredRole)) }));
    }

    [HttpGet]
    public async Task<IActionResult> List(Guid companyId, CancellationToken ct)
    {
        var access = await Access(companyId, ct); if (!access.Allowed) return NotFound();
        return Ok(await db.WorkflowApprovals.AsNoTracking().Where(x => x.CompanyId == companyId)
            .OrderByDescending(x => x.SubmittedAtUtc).Select(x => new { x.Id, x.DocumentType, x.DocumentId, x.DocumentTitle, x.Status, x.SubmittedAtUtc, x.CompletedAtUtc }).ToListAsync(ct));
    }

    [HttpGet("{approvalId:guid}")]
    public async Task<IActionResult> Detail(Guid companyId, Guid approvalId, CancellationToken ct)
    {
        var access = await Access(companyId, ct); if (!access.Allowed) return NotFound();
        var item = await db.WorkflowApprovals.AsNoTracking().Include(x => x.Steps)
            .SingleOrDefaultAsync(x => x.Id == approvalId && x.CompanyId == companyId, ct);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost("submit")]
    public async Task<IActionResult> Submit(Guid companyId, SubmitRequest request, CancellationToken ct)
    {
        var access = await Access(companyId, ct); if (!access.Allowed) return NotFound();
        var type = request.DocumentType?.Trim().ToLowerInvariant();
        var allowedTypes = new[] { "journal", "invoice", "payment", "payroll", "budget" };
        if (type is null || !allowedTypes.Contains(type) || request.DocumentId == Guid.Empty ||
            string.IsNullOrWhiteSpace(request.DocumentTitle) || request.DocumentTitle.Length > 200)
            return BadRequest(new { message = "Document type, ID and title are required." });
        var policy = await db.WorkflowPolicies.AsNoTracking().SingleOrDefaultAsync(x => x.CompanyId == companyId && x.DocumentType == type, ct);
        if (policy is { IsEnabled: false }) return Conflict(new { message = "Workflow is disabled for this document type." });
        // The company policy is authoritative; submitters cannot weaken or replace approval roles.
        var configuredRoles = policy is null ? new[] { "CompanyAdmin" } :
            JsonSerializer.Deserialize<string[]>(policy.ApprovalRolesJson) ?? new[] { "CompanyAdmin" };
        var roles = configuredRoles.Select(x => x?.Trim()).ToArray();
        if (roles.Length > 5 || roles.Any(x => x is not ("CompanyAdmin" or "Owner" or "Accountant")) || roles.Distinct().Count() != roles.Length)
            return BadRequest(new { message = "Approval roles must be CompanyAdmin, Owner or Accountant (maximum five steps)." });
        if (await db.WorkflowApprovals.AnyAsync(x => x.CompanyId == companyId && x.DocumentType == type && x.DocumentId == request.DocumentId &&
            (x.Status == ApprovalStatus.Pending || x.Status == ApprovalStatus.Approved), ct))
            return Conflict(new { message = "An active or completed approval already exists for this document." });

        // Resolve and validate the actual tenant-owned document before creating an approval.
        switch (type)
        {
            case "journal":
                var journal = await db.JournalEntries.SingleOrDefaultAsync(x => x.Id == request.DocumentId && x.CompanyId == companyId, ct);
                if (journal is null) return NotFound(new { message = "Journal entry was not found in this company." });
                if (journal.Status != JournalEntryStatus.Draft) return Conflict(new { message = "Only draft journal entries can be submitted." });
                journal.Status = JournalEntryStatus.PendingApproval;
                break;
            case "invoice":
                var invoice = await db.Invoices.SingleOrDefaultAsync(x => x.Id == request.DocumentId && x.CompanyId == companyId, ct);
                if (invoice is null) return NotFound(new { message = "Invoice was not found in this company." });
                if (invoice.Status != InvoiceStatus.Draft) return Conflict(new { message = "Only draft invoices can be submitted." });
                invoice.Status = InvoiceStatus.PendingApproval;
                break;
            case "payment":
                var payment = await db.TreasuryTransactions.SingleOrDefaultAsync(x => x.Id == request.DocumentId && x.CompanyId == companyId, ct);
                if (payment is null) return NotFound(new { message = "Treasury transaction was not found in this company." });
                if (payment.Type != TreasuryTransactionType.Payment) return BadRequest(new { message = "Only payment transactions can be submitted." });
                if (payment.PaymentStatus != PaymentLifecycleStatus.Draft) return Conflict(new { message = "Only draft payments can be submitted." });
                payment.PaymentStatus = PaymentLifecycleStatus.PendingApproval;
                break;
            case "payroll":
                var payroll = await db.PayrollRuns.SingleOrDefaultAsync(x => x.Id == request.DocumentId && x.CompanyId == companyId, ct);
                if (payroll is null) return NotFound(new { message = "Payroll run was not found in this company." });
                if (payroll.Status != PayrollRunStatus.Calculated) return Conflict(new { message = "Only calculated payroll runs can be submitted." });
                payroll.Status = PayrollRunStatus.PendingApproval;
                break;
            case "budget":
                var budget = await db.Budgets.SingleOrDefaultAsync(x => x.Id == request.DocumentId && x.CompanyId == companyId, ct);
                if (budget is null) return NotFound(new { message = "Budget was not found in this company." });
                if (budget.Status != BudgetStatus.Submitted) return Conflict(new { message = "Only submitted budgets can be submitted for workflow approval." });
                break;
        }
        var approval = new WorkflowApproval { CompanyId = companyId, DocumentType = type, DocumentId = request.DocumentId,
            DocumentTitle = request.DocumentTitle.Trim(), SubmittedByUserId = access.UserId };
        for (var i = 0; i < roles.Length; i++)
            approval.Steps.Add(new WorkflowApprovalStep { Sequence = i + 1, RequiredRole = roles[i]!,
                Status = i == 0 ? ApprovalStepStatus.Pending : ApprovalStepStatus.Waiting,
                DueAtUtc = i == 0 ? DateTime.UtcNow.AddHours(policy?.StepSlaHours ?? 24) : null });
        db.WorkflowApprovals.Add(approval);
        Audit(companyId, approval.Id, access.UserId, "Submitted", $"Submitted {type} document {request.DocumentId}.");
        await NotifyRole(companyId, roles[0]!, "Approval required", $"{approval.DocumentTitle} is waiting for your review.", type, approval.Id, ct);
        await db.SaveChangesAsync(ct);
        return Ok(new { approval.Id, approval.Status, approval.SubmittedAtUtc });
    }

    [HttpGet("sla/overview")]
    public async Task<IActionResult> SlaOverview(Guid companyId, CancellationToken ct)
    {
        var access = await Access(companyId, ct); if (!access.Allowed) return NotFound();
        var now = DateTime.UtcNow;
        var active = await db.WorkflowApprovalSteps.AsNoTracking().Include(x => x.Approval)
            .Where(x => x.Approval.CompanyId == companyId && x.Status == ApprovalStepStatus.Pending)
            .Select(x => new { x.Id, x.ApprovalId, x.Approval.DocumentType, x.Approval.DocumentTitle, x.RequiredRole,
                x.DueAtUtc, x.EscalatedAtUtc, x.EscalationLevel, x.Approval.SubmittedAtUtc })
            .OrderBy(x => x.DueAtUtc).ToListAsync(ct);
        return Ok(new { totalPending = active.Count, overdue = active.Count(x => x.DueAtUtc < now),
            dueSoon = active.Count(x => x.DueAtUtc >= now && x.DueAtUtc <= now.AddHours(4)), items = active });
    }

    [HttpGet("sla/performance")]
    public async Task<IActionResult> SlaPerformance(Guid companyId, [FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken ct)
    {
        var access = await Access(companyId, ct); if (!access.Allowed) return NotFound();
        var start = from ?? DateTime.UtcNow.AddDays(-30); var end = to ?? DateTime.UtcNow;
        if (end < start || (end - start).TotalDays > 366) return BadRequest(new { message = "Invalid date range." });
        var rows = await db.WorkflowApprovalSteps.AsNoTracking().Include(x => x.Approval)
            .Where(x => x.Approval.CompanyId == companyId && x.DecidedAtUtc >= start && x.DecidedAtUtc <= end)
            .Select(x => new { x.RequiredRole, x.Status, x.DecidedAtUtc, x.DueAtUtc, x.Approval.SubmittedAtUtc })
            .ToListAsync(ct);
        return Ok(rows.GroupBy(x => x.RequiredRole).Select(g => new {
            role = g.Key, decidedCount = g.Count(), approvedCount = g.Count(x => x.Status == ApprovalStepStatus.Approved),
            rejectedCount = g.Count(x => x.Status == ApprovalStepStatus.Rejected),
            onTimeCount = g.Count(x => x.DueAtUtc.HasValue && x.DecidedAtUtc <= x.DueAtUtc),
            overdueCount = g.Count(x => x.DueAtUtc.HasValue && x.DecidedAtUtc > x.DueAtUtc),
            averageHours = Math.Round(g.Where(x => x.DecidedAtUtc.HasValue).Average(x => (x.DecidedAtUtc!.Value - x.SubmittedAtUtc).TotalHours), 2)
        }));
    }

    [HttpPost("{approvalId:guid}/approve")]
    public Task<IActionResult> Approve(Guid companyId, Guid approvalId, DecisionRequest request, CancellationToken ct) => Decide(companyId, approvalId, request, true, ct);

    [HttpPost("{approvalId:guid}/reject")]
    public Task<IActionResult> Reject(Guid companyId, Guid approvalId, DecisionRequest request, CancellationToken ct) => Decide(companyId, approvalId, request, false, ct);

    private async Task<IActionResult> Decide(Guid companyId, Guid approvalId, DecisionRequest request, bool approve, CancellationToken ct)
    {
        var access = await Access(companyId, ct); if (!access.Allowed) return NotFound();
        var roles = await db.CompanyMemberships.AsNoTracking().Where(x => x.CompanyId == companyId && x.UserId == access.UserId && x.IsActive).Select(x => x.Role).ToListAsync(ct);
        var item = await db.WorkflowApprovals.Include(x => x.Steps).SingleOrDefaultAsync(x => x.Id == approvalId && x.CompanyId == companyId, ct);
        if (item is null) return NotFound();
        if (item.Status != ApprovalStatus.Pending) return Conflict(new { message = "Approval is already completed." });
        if (item.SubmittedByUserId == access.UserId) return Forbid();
        var step = item.Steps.OrderBy(x => x.Sequence).FirstOrDefault(x => x.Status == ApprovalStepStatus.Pending);
        if (step is null || !roles.Contains(step.RequiredRole)) return Forbid();
        if (request.Comment?.Length > 1000) return BadRequest(new { message = "Comment is too long." });
        if (!approve && string.IsNullOrWhiteSpace(request.Comment)) return BadRequest(new { message = "A rejection comment is required." });
        step.DecidedByUserId = access.UserId; step.DecidedAtUtc = DateTime.UtcNow; step.Comment = request.Comment?.Trim();
        if (!approve)
        {
            step.Status = ApprovalStepStatus.Rejected; item.Status = ApprovalStatus.Rejected; item.CompletedAtUtc = DateTime.UtcNow;
            switch (item.DocumentType)
            {
                case "journal":
                    var journal = await db.JournalEntries.SingleAsync(x => x.Id == item.DocumentId && x.CompanyId == companyId, ct);
                    journal.Status = JournalEntryStatus.Draft;
                    break;
                case "invoice":
                    var invoice = await db.Invoices.SingleAsync(x => x.Id == item.DocumentId && x.CompanyId == companyId, ct);
                    invoice.Status = InvoiceStatus.Draft;
                    break;
                case "payment":
                    var rejectedPayment = await db.TreasuryTransactions.SingleAsync(x => x.Id == item.DocumentId && x.CompanyId == companyId, ct);
                    rejectedPayment.PaymentStatus = PaymentLifecycleStatus.Draft;
                    break;
                case "payroll":
                    var payroll = await db.PayrollRuns.SingleAsync(x => x.Id == item.DocumentId && x.CompanyId == companyId, ct);
                    payroll.Status = PayrollRunStatus.Calculated;
                    break;
                case "budget":
                    var budget = await db.Budgets.SingleAsync(x => x.Id == item.DocumentId && x.CompanyId == companyId, ct);
                    budget.Status = BudgetStatus.Draft;
                    break;
            }
        }
        else
        {
            step.Status = ApprovalStepStatus.Approved;
            var next = item.Steps.OrderBy(x => x.Sequence).FirstOrDefault(x => x.Status == ApprovalStepStatus.Waiting);
            if (next is null)
            {
                item.Status = ApprovalStatus.Approved; item.CompletedAtUtc = DateTime.UtcNow;
                switch (item.DocumentType)
                {
                    case "journal":
                        var journal = await db.JournalEntries.SingleAsync(x => x.Id == item.DocumentId && x.CompanyId == companyId, ct);
                        journal.Status = JournalEntryStatus.Approved;
                        break;
                    case "invoice":
                        var invoice = await db.Invoices.SingleAsync(x => x.Id == item.DocumentId && x.CompanyId == companyId, ct);
                        invoice.Status = InvoiceStatus.Approved;
                        break;
                    case "payment":
                        var approvedPayment = await db.TreasuryTransactions.SingleAsync(x => x.Id == item.DocumentId && x.CompanyId == companyId, ct);
                        approvedPayment.PaymentStatus = PaymentLifecycleStatus.Approved;
                        approvedPayment.ApprovedAtUtc = DateTime.UtcNow;
                        break;
                    case "payroll":
                        var payroll = await db.PayrollRuns.SingleAsync(x => x.Id == item.DocumentId && x.CompanyId == companyId, ct);
                        payroll.Status = PayrollRunStatus.Approved; payroll.ApprovedAtUtc = DateTime.UtcNow;
                        break;
                    case "budget":
                        var budget = await db.Budgets.SingleAsync(x => x.Id == item.DocumentId && x.CompanyId == companyId, ct);
                        budget.Status = BudgetStatus.Approved; budget.ApprovedAtUtc = DateTime.UtcNow;
                        break;
                }
            }
            else
            {
                next.Status = ApprovalStepStatus.Pending;
                var slaHours = await db.WorkflowPolicies.AsNoTracking()
                    .Where(x => x.CompanyId == companyId && x.DocumentType == item.DocumentType)
                    .Select(x => (int?)x.StepSlaHours).SingleOrDefaultAsync(ct) ?? 24;
                next.DueAtUtc = DateTime.UtcNow.AddHours(slaHours);
            }
        }
        Audit(companyId, item.Id, access.UserId, approve ? "StepApproved" : "Rejected",
            approve ? $"Approval step {step.Sequence} approved." : $"Approval rejected: {request.Comment?.Trim()}");
        if (item.Status == ApprovalStatus.Pending)
        {
            var current = item.Steps.First(x => x.Status == ApprovalStepStatus.Pending);
            await NotifyRole(companyId, current.RequiredRole, "Approval step ready", $"{item.DocumentTitle} is ready for step {current.Sequence}.", item.DocumentType, item.Id, ct);
        }
        else
        {
            db.InAppNotifications.Add(new InAppNotification { CompanyId = companyId, UserId = item.SubmittedByUserId,
                Title = item.Status == ApprovalStatus.Approved ? "Document approved" : "Approval rejected",
                Message = item.Status == ApprovalStatus.Approved ? $"{item.DocumentTitle} has been approved." : $"{item.DocumentTitle} was rejected.",
                ResourceType = item.DocumentType, ResourceId = item.Id });
            Audit(companyId, item.Id, access.UserId, item.Status == ApprovalStatus.Approved ? "Completed" : "RejectedFinal", item.Status.ToString());
        }
        await db.SaveChangesAsync(ct);
        return Ok(new { item.Id, item.Status, CompletedAtUtc = item.CompletedAtUtc });
    }
}
