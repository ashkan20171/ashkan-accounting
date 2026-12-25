namespace Ashkan.Accounting.Api.Domain.Entities;

/// <summary>
/// A durable global send permit. A unique minute/slot key coordinates API instances.
/// </summary>
public sealed class EmailRateLimitSlot
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime WindowStartUtc { get; set; }
    public int SlotNumber { get; set; }
    public Guid OutboxMessageId { get; set; }
    public DateTime ReservedAtUtc { get; set; } = DateTime.UtcNow;
}
