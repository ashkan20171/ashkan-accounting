namespace Ashkan.Accounting.Api.Domain.Entities;

public enum JournalEntryStatus { Draft = 1, PendingApproval = 2, Approved = 3, Posted = 4, Reversed = 5 }

public sealed class JournalEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Guid FiscalYearId { get; set; }
    public string Number { get; set; } = string.Empty;
    public DateOnly EntryDate { get; set; }
    public string? Description { get; set; }
    public JournalEntryStatus Status { get; set; } = JournalEntryStatus.Draft;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public ICollection<JournalEntryLine> Lines { get; set; } = new List<JournalEntryLine>();
}
