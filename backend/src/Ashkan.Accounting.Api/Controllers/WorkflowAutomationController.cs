using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Ashkan.Accounting.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/companies/{companyId:guid}/workflow-automation")]
public sealed class WorkflowAutomationController(AccountingDbContext db) : ControllerBase
{
    [HttpGet("rules")]
    public async Task<IActionResult> Rules(Guid companyId, CancellationToken ct)
    {
        if (!await IsMember(companyId, ct)) return NotFound();
        return Ok(await db.WorkflowAutomationRules.AsNoTracking().Where(x => x.CompanyId == companyId)
            .OrderBy(x => x.Priority).ToListAsync(ct));
    }

    [HttpPost("rules")]
    public async Task<IActionResult> CreateRule(Guid companyId, WorkflowAutomationRuleRequest request, CancellationToken ct)
    {
        if (!await IsAdmin(companyId, ct)) return Forbid();
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Length > 160 ||
            string.IsNullOrWhiteSpace(request.TriggerEvent) || request.TriggerEvent.Length > 100 ||
            string.IsNullOrWhiteSpace(request.ActionType) || request.ActionType.Length > 80 ||
            request.Priority < 0 || request.Priority > 10000 ||
            !ValidJson(request.ConditionJson) || !ValidJson(request.ActionConfigJson))
            return BadRequest(new { message = "Rule configuration is invalid." });
        var row = new WorkflowAutomationRule { CompanyId = companyId, Name = request.Name.Trim(),
            TriggerEvent = request.TriggerEvent.Trim(), ConditionJson = request.ConditionJson,
            ActionType = request.ActionType.Trim(), ActionConfigJson = request.ActionConfigJson,
            Priority = request.Priority, RequiresHumanApproval = request.RequiresHumanApproval };
        db.WorkflowAutomationRules.Add(row);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Rules), new { companyId }, row);
    }

    [HttpPatch("rules/{id:guid}/enabled")]
    public async Task<IActionResult> SetRuleEnabled(Guid companyId, Guid id, [FromBody] bool enabled, CancellationToken ct)
    {
        if (!await IsAdmin(companyId, ct)) return Forbid();
        var row = await db.WorkflowAutomationRules.SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == id, ct);
        if (row is null) return NotFound();
        row.IsEnabled = enabled; row.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Ok(new { row.Id, row.IsEnabled });
    }

    [HttpGet("schedules")]
    public async Task<IActionResult> Schedules(Guid companyId, CancellationToken ct)
    {
        if (!await IsMember(companyId, ct)) return NotFound();
        return Ok(await db.AccountingScheduledAutomations.AsNoTracking().Where(x => x.CompanyId == companyId)
            .OrderBy(x => x.NextRunAtUtc).ToListAsync(ct));
    }

    [HttpPost("schedules")]
    public async Task<IActionResult> CreateSchedule(Guid companyId, ScheduleAutomationRequest request, CancellationToken ct)
    {
        if (!await IsAdmin(companyId, ct)) return Forbid();
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Length > 160 ||
            string.IsNullOrWhiteSpace(request.EventType) || request.EventType.Length > 100 ||
            !TimeSpan.TryParse(request.Interval, out var interval) || interval < TimeSpan.FromMinutes(1) ||
            !ValidJson(request.PayloadJson))
            return BadRequest(new { message = "Schedule is invalid. Interval must be at least one minute in TimeSpan format." });
        var row = new AccountingScheduledAutomation { CompanyId = companyId, Name = request.Name.Trim(),
            EventType = request.EventType.Trim(), PayloadJson = request.PayloadJson, CronExpression = interval.ToString(),
            NextRunAtUtc = request.FirstRunAtUtc ?? DateTime.UtcNow.Add(interval) };
        db.AccountingScheduledAutomations.Add(row);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Schedules), new { companyId }, row);
    }

    [HttpPatch("schedules/{id:guid}/enabled")]
    public async Task<IActionResult> SetScheduleEnabled(Guid companyId, Guid id, [FromBody] bool enabled, CancellationToken ct)
    {
        if (!await IsAdmin(companyId, ct)) return Forbid();
        var row = await db.AccountingScheduledAutomations.SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == id, ct);
        if (row is null) return NotFound();
        row.IsEnabled = enabled;
        await db.SaveChangesAsync(ct);
        return Ok(new { row.Id, row.IsEnabled });
    }


    [HttpGet("outbox")]
    public async Task<IActionResult> Outbox(Guid companyId, [FromQuery] OutboxMessageStatus? status, CancellationToken ct)
    {
        if (!await IsMember(companyId, ct)) return NotFound();
        var query = db.AccountingOutboxMessages.AsNoTracking().Where(x => x.CompanyId == companyId);
        if (status.HasValue) query = query.Where(x => x.Status == status.Value);
        return Ok(await query.OrderByDescending(x => x.OccurredAtUtc).Take(250).ToListAsync(ct));
    }

    [HttpGet("outbox/{id:guid}/attempts")]
    public async Task<IActionResult> OutboxAttempts(Guid companyId, Guid id, CancellationToken ct)
    {
        if (!await IsMember(companyId, ct)) return NotFound();
        var exists = await db.AccountingOutboxMessages.AnyAsync(x => x.CompanyId == companyId && x.Id == id, ct);
        if (!exists) return NotFound();
        return Ok(await db.AccountingOutboxDeliveryAttempts.AsNoTracking()
            .Where(x => x.OutboxMessageId == id).OrderBy(x => x.AttemptNumber).ToListAsync(ct));
    }

    [HttpPost("outbox/{id:guid}/requeue")]
    public async Task<IActionResult> RequeueOutbox(Guid companyId, Guid id, CancellationToken ct)
    {
        if (!await IsAdmin(companyId, ct)) return Forbid();
        var row = await db.AccountingOutboxMessages.SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == id, ct);
        if (row is null) return NotFound();
        if (row.Status != OutboxMessageStatus.DeadLettered) return Conflict(new { message = "Only dead-lettered messages can be requeued." });
        row.Status = OutboxMessageStatus.Pending; row.AttemptCount = 0; row.LastError = null;
        row.NextAttemptAtUtc = DateTime.UtcNow; row.LeaseOwner = null; row.LeaseExpiresAtUtc = null;
        await db.SaveChangesAsync(ct);
        return Accepted(new { row.Id, row.Status });
    }


    [HttpGet("webhooks")]
    public async Task<IActionResult> Webhooks(Guid companyId, CancellationToken ct)
    {
        if (!await IsMember(companyId, ct)) return NotFound();
        return Ok(await db.WebhookSubscriptions.AsNoTracking().Where(x => x.CompanyId == companyId)
            .Select(x => new { x.Id, x.Name, x.EndpointUrl, x.EventTypesJson, x.IsEnabled, x.CreatedAtUtc, x.LastDeliveryAtUtc })
            .ToListAsync(ct));
    }

    [HttpPost("webhooks")]
    public async Task<IActionResult> CreateWebhook(Guid companyId, CreateWebhookRequest request, CancellationToken ct)
    {
        if (!await IsAdmin(companyId, ct)) return Forbid();
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Length > 160 ||
            !Uri.TryCreate(request.EndpointUrl, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps ||
            !ValidJson(request.EventTypesJson)) return BadRequest(new { message = "Webhook configuration is invalid; HTTPS and a JSON event array are required." });
        using var eventJson = System.Text.Json.JsonDocument.Parse(request.EventTypesJson);
        if (eventJson.RootElement.ValueKind != System.Text.Json.JsonValueKind.Array ||
            eventJson.RootElement.GetArrayLength() == 0 || eventJson.RootElement.GetArrayLength() > 50 ||
            eventJson.RootElement.EnumerateArray().Any(x => x.ValueKind != System.Text.Json.JsonValueKind.String))
            return BadRequest(new { message = "EventTypesJson must be an array of event names." });
        var secret = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        var row = new WebhookSubscription { CompanyId = companyId, Name = request.Name.Trim(),
            EndpointUrl = uri.ToString(), EventTypesJson = request.EventTypesJson, SigningSecret = secret };
        db.WebhookSubscriptions.Add(row);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Webhooks), new { companyId }, new { row.Id, row.Name, row.EndpointUrl, row.EventTypesJson, signingSecret = secret });
    }

    [HttpPatch("webhooks/{id:guid}/enabled")]
    public async Task<IActionResult> SetWebhookEnabled(Guid companyId, Guid id, [FromBody] bool enabled, CancellationToken ct)
    {
        if (!await IsAdmin(companyId, ct)) return Forbid();
        var row = await db.WebhookSubscriptions.SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == id, ct);
        if (row is null) return NotFound();
        row.IsEnabled = enabled;
        await db.SaveChangesAsync(ct);
        return Ok(new { row.Id, row.IsEnabled });
    }

    [HttpGet("webhooks/{id:guid}/deliveries")]
    public async Task<IActionResult> WebhookDeliveries(Guid companyId, Guid id, CancellationToken ct)
    {
        if (!await IsMember(companyId, ct)) return NotFound();
        var exists = await db.WebhookSubscriptions.AnyAsync(x => x.CompanyId == companyId && x.Id == id, ct);
        if (!exists) return NotFound();
        return Ok(await db.WebhookDeliveries.AsNoTracking().Where(x => x.CompanyId == companyId && x.SubscriptionId == id)
            .OrderByDescending(x => x.AttemptedAtUtc).Take(200).ToListAsync(ct));
    }

    private async Task<bool> IsMember(Guid companyId, CancellationToken ct) =>
        CompanyAccess.TryGetUserId(User, out var uid) && await CompanyAccess.IsMemberAsync(db, uid, companyId, ct);
    private async Task<bool> IsAdmin(Guid companyId, CancellationToken ct) =>
        CompanyAccess.TryGetUserId(User, out var uid) && await CompanyAccess.IsCompanyAdminAsync(db, uid, companyId, ct);
    private static bool ValidJson(string value) { try { using var _ = System.Text.Json.JsonDocument.Parse(value); return value.Length <= 4000; } catch { return false; } }
}

public sealed record WorkflowAutomationRuleRequest(string Name, string TriggerEvent, string ConditionJson,
    string ActionType, string ActionConfigJson, int Priority = 100, bool RequiresHumanApproval = true);
public sealed record ScheduleAutomationRequest(string Name, string EventType, string PayloadJson,
    string Interval, DateTime? FirstRunAtUtc = null);

public sealed record CreateWebhookRequest(string Name, string EndpointUrl, string EventTypesJson);
