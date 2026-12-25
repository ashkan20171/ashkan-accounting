# Ashkan Accounting — Phase 14: Budgeting & Cost Control

## Included
- Company/fiscal-year budgets with version identifiers and annual/monthly/quarterly period types.
- Budget lines by ledger account, cost center, department and date range.
- Draft → Submitted → Approved workflow; only drafts are editable.
- Performance comparison of approved budgets with posted ledger activity.
- Variance amount and percentage calculations.
- Persian/English workspace entry.
- Stimulsoft starter templates: BudgetOverview, BudgetVsActual, BudgetVarianceAnalysis, CostCenterBudget.

## API
Base route: `/api/companies/{companyId}/budgets`
- `GET/POST` budgets
- `POST {budgetId}/lines`; `GET {budgetId}/lines`
- `POST {budgetId}/submit`
- `POST {budgetId}/approve` (CompanyAdmin/Owner only)
- `GET {budgetId}/performance`

Enums: BudgetStatus 1 Draft, 2 Submitted, 3 Approved, 4 Rejected, 5 Archived.
BudgetPeriodType 1 Annual, 2 Monthly, 3 Quarterly.
BudgetLineType 1 Expense, 2 Revenue, 3 Capital.

Performance derives actuals from posted journal-entry lines within each budget line date range. Revenue uses credit minus debit; expense/capital use debit minus credit. This is a basic account-code/date comparison, not a complete analytic allocation engine.

## Migration
Package Manager Console:
```powershell
Add-Migration AddBudgetingAndCostControl
Update-Database
```
CLI:
```bash
dotnet ef migrations add AddBudgetingAndCostControl --project src/Ashkan.Accounting.Api
dotnet ef database update --project src/Ashkan.Accounting.Api
```

## Limitations
- Cost center and department codes are stored on budget lines; actual journal lines are not yet dimension-tagged, so comparison is account-code/date based and does not provide true cost-center actuals yet.
- Budget alerts are not yet sent as notifications; UI is a workspace shell.
- No purchase commitments, rolling forecast or budget transfer workflow yet.
- `.mrt` files are starter placeholders; complete design and bind datasets in Stimulsoft Designer before production.
- No .NET build, SQL Server migration, API integration test or frontend dependency build was run. ZIP integrity and source-level checks only.
