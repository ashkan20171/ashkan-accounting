# Phase 11 — Advanced Financial Reporting & Tax Summary

## Delivered
- Company- and fiscal-year-scoped tax summary API based on non-draft, non-cancelled invoices.
- Tax transaction register API with optional date filters and a 5,000-row cap.
- Starter Stimulsoft report definitions: `TaxSummary.mrt`, `TaxTransactions.mrt`.
- Health endpoint version updated to `0.11.0`.

## API
- `GET /api/companies/{companyId}/tax/summary?fiscalYearId={guid}`
- `GET /api/companies/{companyId}/tax/transactions?fiscalYearId={guid}&from=YYYY-MM-DD&to=YYYY-MM-DD`

Both endpoints require authentication and company membership. The endpoints summarize tax values already stored on invoices; they do not calculate statutory tax liability, determine deductible input tax, or submit a tax return.

## Database
No schema changes are required in this phase. Existing invoice `TaxTotal`, `Subtotal`, `DiscountTotal`, and `GrandTotal` values are queried.

## Stimulsoft
The `.mrt` files are starter definitions only. Bind their business objects to the corresponding API result and complete page layout, localization, parameters, and viewer integration before production use. A valid Stimulsoft license is required for licensed deployments.

## Validation
Run `dotnet build backend/AshkanAccounting.sln` and `dotnet test backend/AshkanAccounting.sln` in a .NET 8 SDK environment. Run `npm ci` and `npm run build` in `frontend`. Apply no migration for this phase.
