namespace Ashkan.Accounting.Api.Domain.Entities;
public sealed class AccountingOutboxDeliveryAttempt
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OutboxMessageId { get; set; }
    public int AttemptNumber { get; set; }
    public string HandlerName { get; set; } = string.Empty;
    public bool Succeeded { get; set; }
    public DateTime AttemptedAtUtc { get; set; } = DateTime.UtcNow;
    public string? ErrorMessage { get; set; }
}
