# Phase 16 — Operational Project & Cost-Center Integration

## Delivered
This phase extends Phase 15 dimensions into source/operational records and generated journal entries:
- Sales/purchase invoices accept optional `projectId` and `costCenterId`; invoice issue copies both dimensions to every generated journal line.
- Treasury receipt/payment creation accepts both dimensions and assigns them to the two generated journal lines and the treasury transaction.
- Inventory accounting batch posting accepts dimensions and assigns them to each generated journal line and stock movement.
- Payroll run creation stores the selected project and cost center as run-level context. This phase does not create payroll journal entries.
- Fixed asset registration stores project and cost center dimensions. This phase does not generate acquisition/depreciation journal entries.
- Existing project profitability and cost-center performance endpoints can now include operationally generated journal lines where the corresponding posting flow is implemented.

## API request changes
All fields are optional to preserve compatibility with older clients:
- `POST /api/companies/{companyId}/commerce/invoices`: add `projectId`, `costCenterId`.
- `POST /api/companies/{companyId}/treasury/transactions`: add `projectId`, `costCenterId`.
- `POST /api/companies/{companyId}/inventory/accounting/post-movements`: add `projectId`, `costCenterId` (applies to the selected batch).
- `POST /api/companies/{companyId}/payroll/runs`: add `projectId`, `costCenterId` as run-level tags.
- `POST /api/companies/{companyId}/fixed-assets`: add `projectId`, `costCenterId`.

Every supplied ID is validated against the same company; cancelled projects and inactive cost centers are rejected. Journal dimensions are set on generated lines for invoice, treasury and inventory postings.

## Database migration (Visual Studio Package Manager Console)
```powershell
Add-Migration IntegrateOperationalProjectCostDimensions
Update-Database
```
Use `Ashkan.Accounting.Api` as the Default project and Startup project.

## Stimulsoft templates
- `ProjectCostAllocation.mrt`
- `OperationalDimensionAudit.mrt`
- `ProjectCostCenterProfitability.mrt`

These are starter report shells. Complete data binding, grouping, localization and print layouts in Stimulsoft Designer.

## Boundaries / remaining work
- Payroll runs and fixed assets store dimensions, but there is no payroll posting workflow or fixed-asset acquisition/depreciation journal posting workflow in the existing codebase; their tags do not yet create ledger actuals.
- Inventory posting accepts one project/cost-center pair per batch, so mixed-dimension batches should be split by dimension.
- Invoice dimensions are header-level; line-by-line project/cost-center allocations inside one invoice are not supported yet.
- Treasury transactions are tagged at transaction level and both journal lines inherit the same dimensions; split allocations across projects are not supported.
- Existing manual journal entries can already assign dimensions through the Phase 15 request fields.
- No automatic dimension inference from employee department, branch, warehouse or product is performed.
- No .NET SDK was available in the execution environment, so .NET build, SQL Server migration, API tests and Vite production build were not run.

## Upgrade notes
Existing records have null dimensions and remain valid. Apply the migration before using the new request fields.
