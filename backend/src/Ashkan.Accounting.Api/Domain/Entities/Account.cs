namespace Ashkan.Accounting.Api.Domain.Entities;

public enum AccountType { Asset = 1, Liability = 2, Equity = 3, Revenue = 4, Expense = 5 }
public enum AccountLevel { Group = 1, General = 2, Subsidiary = 3, Detail = 4 }

public sealed class Account
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Guid? ParentId { get; set; }
    public Account? Parent { get; set; }
    public ICollection<Account> Children { get; set; } = new List<Account>();
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public AccountType Type { get; set; }
    public AccountLevel Level { get; set; }
    public bool IsActive { get; set; } = true;
    public bool AllowsPosting { get; set; }
}
