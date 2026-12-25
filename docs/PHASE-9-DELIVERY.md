# Phase 09 — Inventory Accounting Integration

This phase introduces company-scoped inventory control-account mapping and an idempotent transfer of eligible stock movements into **draft** double-entry journal entries.

## New endpoints (JWT required)

- `GET /api/companies/{companyId}/inventory/accounting/mapping`
- `PUT /api/companies/{companyId}/inventory/accounting/mapping`
- `POST /api/companies/{companyId}/inventory/accounting/post-movements`
- `GET /api/companies/{companyId}/inventory/accounting/valuation?asOf=YYYY-MM-DD`

Only CompanyAdmin can change account mappings or create posting batches. Read access is restricted to company members. Every mapped account must belong to the same company, be active, and allow posting.

## Posting rules

- Purchase receipt: Dr Inventory / Cr Goods Received Not Invoiced.
- Sales issue: Dr Cost of Goods Sold / Cr Inventory.
- Positive adjustment: Dr Inventory / Cr Inventory Adjustment.
- Negative adjustment: Dr Inventory Adjustment / Cr Inventory.
- Sales return (stock returned): Dr Inventory / Cr Sales Return Cost Offset.
- Purchase return: Dr Goods Received Not Invoiced / Cr Inventory.
- Inter-warehouse transfers are rejected from this workflow because they do not change company-wide inventory value and should not create a company-level journal entry.

Each stock movement can be posted only once. A unique `InventoryPostingBatches.StockMovementId` index protects idempotency. Created journal entries are **Draft** and are not posted automatically; existing approval and posting controls remain authoritative. The endpoint rejects movements outside the selected open fiscal year. Requests are limited to 200 movement IDs.

## Important accounting boundaries

- This is an integration foundation, not a fully automated invoice-to-stock workflow. Invoice issuance does not yet create stock movements automatically.
- Purchase receipts use the configured GRNI account; matching the receipt to supplier invoice and clearing GRNI is a later accounts-payable workflow.
- Sales issues use the movement's recorded total cost. The stock valuation endpoint aggregates movement costs and is a reconciliation aid; it is not a substitute for a full dated moving-average/FIFO valuation engine.
- Cost layers, negative stock prevention under concurrent transactions, warehouse-level costing, landed cost allocation, period-end inventory reconciliation, and reversal workflows for posted inventory journals require additional implementation and tests before production use.
- The Stimulsoft `InventoryAccountingPosting.mrt` file is a template shell. Bind its dictionary to a server-side, company-scoped dataset before production rendering. A valid Stimulsoft license is required for licensed deployment.

## Database migration (Visual Studio Package Manager Console)

Select `Ashkan.Accounting.Api` as Default Project:

```powershell
Add-Migration AddInventoryAccountingIntegration
Update-Database
```

Or from the API project directory:

```bash
dotnet ef migrations add AddInventoryAccountingIntegration
dotnet ef database update
```

## Verification

Run `dotnet test backend/AshkanAccounting.sln` and apply the migration against a disposable SQL Server database. This delivery is source-level only; compilation, migration execution, concurrency tests and Stimulsoft rendering must be verified in the target development environment before financial use.
