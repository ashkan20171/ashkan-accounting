namespace Ashkan.Accounting.Api.Domain.Entities;

public enum ChequeDirection { Received = 1, Issued = 2 }
public enum ChequeStatus { Registered = 1, Deposited = 2, Cleared = 3, Bounced = 4, Cancelled = 5, Returned = 6 }

public sealed class Cheque
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Guid? BankAccountId { get; set; }
    public ChequeDirection Direction { get; set; }
    public ChequeStatus Status { get; set; } = ChequeStatus.Registered;
    public string Number { get; set; } = string.Empty;
    public string BankName { get; set; } = string.Empty;
    public string? BranchName { get; set; }
    public string PartyName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string CurrencyCode { get; set; } = "IRR";
    public DateOnly IssueDate { get; set; }
    public DateOnly DueDate { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
