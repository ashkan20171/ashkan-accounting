# Phase 24 — Advanced Bank Reconciliation Controls

## Delivered
- Added import batch history storage and a company/bank-scoped history endpoint. The current Phase 23 upload route is retained; batch rows are not yet automatically persisted by that legacy route and must be wired into its upload transaction before production use.
- Added partial allocation records allowing one treasury transaction to be allocated across multiple statement lines, with strict same-bank, same-currency and direction checks. Legacy Phase 23 group matches remain unchanged.
- Added bank reconciliation periods with opening/closing balances, statement movement, calculated closing balance and exception status.
- Added Stimulsoft starter templates: `BankImportBatchAudit.mrt`, `BankReconciliationPeriod.mrt`, `BankAllocationRegister.mrt`.
- Added bank-feed integration seam as a future provider adapter boundary; no live bank connector or credentials are included.

## Migration
Run in Visual Studio Package Manager Console:
```powershell
Add-Migration AddAdvancedBankReconciliationControls
Update-Database
```

## API routes
- `GET /api/companies/{companyId}/bank-reconciliation/advanced/import-batches?bankAccountId=...`
- `POST /api/companies/{companyId}/bank-reconciliation/advanced/allocations`
- `POST /api/companies/{companyId}/bank-reconciliation/advanced/periods`
- `GET /api/companies/{companyId}/bank-reconciliation/advanced/periods?bankAccountId=...`
- `GET /api/companies/{companyId}/bank-reconciliation/advanced/allocation-summary?bankAccountId=...`

## Important controls and limitations
- Allocations require at least two distinct statement lines and currently allocate one treasury transaction across multiple statement lines. The inverse (one statement line to multiple transactions) remains supported by Phase 23 grouped matching, not by the new partial-allocation endpoint.
- Allocation totals are validated against the treasury transaction amount; a non-zero allowed difference is explicitly supplied by the caller. No automatic FX conversion is performed. Different currencies are rejected.
- Reconciliation period calculation uses imported statement-line movement, not an external bank balance feed. It is an arithmetic control, not proof of bank confirmation.
- Import-batch entity and history endpoint are present, but the existing Phase 23 import endpoint has not yet been modified to create batch rows; this integration is a known follow-up.
- Bank-feed provider interface, OAuth, credentials, live sync, automatic fee journals and FX gain/loss postings are not implemented.
- Stimulsoft files are starter shells and require data-source binding and layout work in Stimulsoft Designer.

## Verification
Static source checks and ZIP integrity checks only. .NET build, NuGet restore, EF migration, SQL Server integration tests, API tests and Vite build were not run in this environment.
