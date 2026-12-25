namespace Ashkan.Accounting.Api.Domain.Entities;
public enum BudgetStatus { Draft=1, Submitted=2, Approved=3, Rejected=4, Archived=5 }
public enum BudgetPeriodType { Annual=1, Monthly=2, Quarterly=3 }
public enum BudgetLineType { Expense=1, Revenue=2, Capital=3 }
public sealed class Budget {
 public Guid Id {get;set;}=Guid.NewGuid(); public Guid CompanyId {get;set;} public Guid FiscalYearId {get;set;}
 public string Name {get;set;}=""; public string VersionCode {get;set;}="V1"; public BudgetPeriodType PeriodType {get;set;}=BudgetPeriodType.Monthly;
 public BudgetStatus Status {get;set;}=BudgetStatus.Draft; public string CurrencyCode {get;set;}="IRR";
 public DateTime CreatedAtUtc {get;set;}=DateTime.UtcNow; public DateTime? ApprovedAtUtc {get;set;}
 public ICollection<BudgetLine> Lines {get;set;}=new List<BudgetLine>();
}
public sealed class BudgetLine {
 public Guid Id {get;set;}=Guid.NewGuid(); public Guid BudgetId {get;set;} public Guid? AccountId {get;set;}
 public string AccountCode {get;set;}=""; public string AccountName {get;set;}="";
 public string? CostCenterCode {get;set;} public string? DepartmentCode {get;set;}
 public BudgetLineType LineType {get;set;} public DateOnly PeriodStart {get;set;} public DateOnly PeriodEnd {get;set;}
 public decimal PlannedAmount {get;set;} public string? Notes {get;set;}
}
