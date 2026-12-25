# Phase 15 — Project & Cost Accounting

## Scope
- Company-scoped project registry with unique project codes, contract value, customer, date range and lifecycle status.
- Company-scoped cost-center registry with department metadata and activation control.
- Optional `ProjectId` and `CostCenterId` dimensions on every journal-entry line.
- Dimension validation on journal-entry create/update, and preservation of dimensions on reversal entries.
- Project profitability based on **posted** journal lines and revenue/expense account types.
- Cost-center debit/credit activity and project ledger endpoints.
- React workspace in Persian/English with project and cost-center summaries.

## API
Base route: `/api/companies/{companyId}/project-costing`

| Method | Route | Purpose |
|---|---|---|
| GET / POST | `/projects` | List / create projects |
| PATCH | `/projects/{projectId}/status` | Change project status |
| GET / POST | `/cost-centers` | List / create cost centers |
| PATCH | `/cost-centers/{costCenterId}/active?active=true` | Activate/deactivate |
| GET | `/project-performance` | Project revenue, expense, profit and margin; optional `projectId`, `from`, `to` |
| GET | `/cost-center-performance` | Debit, credit and net activity; optional `from`, `to` |
| GET | `/project-ledger/{projectId}` | Posted journal lines; optional `from`, `to` |

All endpoints require authentication and company membership.

## Journal-entry payload
Each line accepts optional `projectId` and `costCenterId` in addition to account, description, debit and credit. Both IDs are validated against the active company. Existing requests remain compatible because both fields are optional.

## Stimulsoft
Starter templates:
- `ProjectProfitability.mrt`
- `CostCenterPerformance.mrt`
- `ProjectLedger.mrt`

These are report shells, not finished visual reports. Bind the corresponding API result schemas and design Persian/English layouts in Stimulsoft Designer before production use.

## Database migration (Visual Studio Package Manager Console)
Set the Default project to `Ashkan.Accounting.Api` and Startup project to the API, then run:

```powershell
Add-Migration AddProjectAndCostAccounting
Update-Database
```

CLI alternative:

```powershell
dotnet ef migrations add AddProjectAndCostAccounting --project backend/src/Ashkan.Accounting.Api --startup-project backend/src/Ashkan.Accounting.Api
dotnet ef database update --project backend/src/Ashkan.Accounting.Api --startup-project backend/src/Ashkan.Accounting.Api
```

## Important accounting boundaries
- Only posted journal entries are included in actuals.
- Project revenue/expense is calculated from accounts classified as `Revenue` and `Expense`. Other account types are not included in project profit.
- Cost-center net activity is debit minus credit across all assigned accounts; it is an activity indicator, not a standalone profitability measure.
- Dimensions are currently captured at journal-entry-line level. Existing invoice, payroll, treasury, inventory and fixed-asset posting workflows do not yet automatically propagate project/cost-center dimensions. Those integrations are a follow-on phase.
- This phase does not implement project billing, WIP capitalization, revenue recognition, contract milestone management, or project-specific budget allocation.
- The frontend provides registry and summary screens; it does not yet provide a complete journal-entry editor for assigning dimensions. Existing API clients can send the optional IDs.

## Verification
ZIP integrity and static source/config checks were performed. A .NET build, EF migration against SQL Server, API integration tests and Vite production build were not run in this environment.
