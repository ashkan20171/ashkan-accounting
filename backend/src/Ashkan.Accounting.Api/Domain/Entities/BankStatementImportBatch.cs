namespace Ashkan.Accounting.Api.Domain.Entities;

public sealed class BankStatementImportBatch
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Guid BankAccountId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FileType { get; set; } = string.Empty;
    public int TotalRows { get; set; }
    public int ImportedRows { get; set; }
    public int DuplicateRows { get; set; }
    public int InvalidRows { get; set; }
    public string Status { get; set; } = "Completed";
    public string? ErrorSummary { get; set; }
    public Guid ImportedByUserId { get; set; }
    public DateTime ImportedAtUtc { get; set; } = DateTime.UtcNow;
}
