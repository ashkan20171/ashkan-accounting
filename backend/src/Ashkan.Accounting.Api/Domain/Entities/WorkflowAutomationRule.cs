namespace Ashkan.Accounting.Api.Domain.Entities;
public sealed class WorkflowAutomationRule
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string TriggerEvent { get; set; } = string.Empty;
    public string ConditionJson { get; set; } = "{}";
    public string ActionType { get; set; } = "CreateNotification";
    public string ActionConfigJson { get; set; } = "{}";
    public int Priority { get; set; } = 100;
    public bool IsEnabled { get; set; } = true;
    public bool RequiresHumanApproval { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
