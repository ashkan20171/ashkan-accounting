using System.Text.Json;
using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Workflow;

public sealed class WorkflowAutomationActionHandler(AccountingDbContext db, ILogger<WorkflowAutomationActionHandler> logger) : IAccountingOutboxHandler
{
    public string Name => "WorkflowAutomationActions";

    public async Task HandleAsync(AccountingOutboxMessage message, CancellationToken cancellationToken)
    {
        var rules = await db.WorkflowAutomationRules.Where(x => x.CompanyId == message.CompanyId &&
            x.IsEnabled && x.TriggerEvent == message.EventType).OrderBy(x => x.Priority).ToListAsync(cancellationToken);
        using var payload = JsonDocument.Parse(message.PayloadJson);
        foreach (var rule in rules)
        {
            if (!Matches(rule.ConditionJson, payload.RootElement)) continue;
            if (rule.ActionType != "NotifyCompanyAdmins")
            {
                logger.LogWarning("Unsupported workflow action {ActionType} on rule {RuleId}", rule.ActionType, rule.Id);
                continue;
            }

            using var config = JsonDocument.Parse(rule.ActionConfigJson);
            var title = ReadText(config.RootElement, "title") ?? rule.Name;
            var body = ReadText(config.RootElement, "message") ?? $"Automation rule '{rule.Name}' matched event '{message.EventType}'.";
            title = title.Length > 160 ? title[..160] : title;
            body = body.Length > 1000 ? body[..1000] : body;

            var admins = await db.CompanyMemberships.Where(x => x.CompanyId == message.CompanyId &&
                (x.Role == "CompanyAdmin" || x.Role == "Owner")).Select(x => x.UserId).Distinct().ToListAsync(cancellationToken);
            foreach (var userId in admins)
            {
                var alreadyExists = await db.InAppNotifications.AnyAsync(x => x.CompanyId == message.CompanyId &&
                    x.UserId == userId && x.ResourceType == "OutboxMessage" && x.ResourceId == message.Id &&
                    x.Title == title, cancellationToken);
                if (!alreadyExists)
                    db.InAppNotifications.Add(new InAppNotification { CompanyId = message.CompanyId, UserId = userId,
                        Category = "automation", Title = title, Message = body, ResourceType = "OutboxMessage", ResourceId = message.Id });
            }
        }
        await db.SaveChangesAsync(cancellationToken);
    }

    private static bool Matches(string conditionJson, JsonElement payload)
    {
        using var condition = JsonDocument.Parse(conditionJson);
        if (condition.RootElement.ValueKind != JsonValueKind.Object) return false;
        foreach (var property in condition.RootElement.EnumerateObject())
        {
            if (property.NameEquals("matchAll") && property.Value.ValueKind == JsonValueKind.True) continue;
            if (!payload.TryGetProperty(property.Name, out var actual)) return false;
            if (actual.ToString() != property.Value.ToString()) return false;
        }
        return true;
    }

    private static string? ReadText(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
