# Phase 08 — Inventory & Warehouse Management

## Scope
- Company-scoped product and warehouse master data.
- Append-only stock movement ledger.
- Receipts, issues, adjustments and warehouse transfers.
- Warehouse-level stock on hand, reorder alerts and inventory valuation.
- Weighted-average cost update on inbound movements; outbound movements use the current average cost.
- React inventory center with bilingual labels and live API reads.
- Stimulsoft report templates: `InventoryValuation.mrt` and `StockCard.mrt`.

## Database migration (Visual Studio Package Manager Console)
Set `Ashkan.Accounting.Api` as the Default project, then run:

```powershell
Add-Migration AddInventoryAndWarehouseManagement
Update-Database
```

## API routes
All routes require authentication and are scoped to `companyId`:
- `GET/POST /api/companies/{companyId}/inventory/products`
- `GET/POST /api/companies/{companyId}/inventory/warehouses`
- `GET /api/companies/{companyId}/inventory/stock?warehouseId=...`
- `GET /api/companies/{companyId}/inventory/movements?productId=...&warehouseId=...`
- `POST /api/companies/{companyId}/inventory/movements/receipt`
- `POST /api/companies/{companyId}/inventory/movements/issue`
- `POST /api/companies/{companyId}/inventory/movements/adjustment`
- `POST /api/companies/{companyId}/inventory/movements/transfer`

## Important accounting boundary
This phase establishes the stock subledger. It does not yet automatically post inventory/COGS journal entries or link individual invoice lines to product stock movements. That integration is intentionally reserved for the next commerce-costing phase, so the system does not create unbalanced or duplicate accounting entries.

## Controls and limitations
- Negative stock is rejected for issue, transfer-out and adjustment-out.
- Transfers are written as paired movements inside a database transaction.
- Stock movement records are not edited in place; corrections should be represented by compensating movements. A dedicated reversal endpoint and approval workflow remain future work.
- Weighted average cost is maintained at company/product level. Per-warehouse valuation layers, FIFO layers, serial/lot tracking, expiry dates, and concurrent-write serialization are not included yet.
- Only company administrators can create master data and post stock movements in this phase; finer permissions can be added later.
- Stimulsoft templates are starter layouts. Dataset binding, final visual layout, export verification, and licensed runtime verification remain required.

## Validation
Source structure was inspected. Build, EF migration, SQL Server integration tests, and Stimulsoft rendering must be run in a development environment with .NET 8 SDK, SQL Server, Node.js dependencies, and a valid Stimulsoft license.
