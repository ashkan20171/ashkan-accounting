# Phase 10 — Receivables & Payables

## Added
- Invoice settlement allocation entity with company scope.
- Open invoice listing with settled/outstanding totals.
- Allocation of a treasury receipt to sales invoices and payment to purchase invoices.
- Prevents reusing a treasury transaction, currency mismatch, over-allocation, and allocation to draft/cancelled invoices.
- Aging endpoint grouped into 1–30, 31–60, 61–90 and 90+ day buckets.
- Stimulsoft report shells: ReceivablesAging.mrt, PayablesAging.mrt, InvoiceSettlementRegister.mrt.

## API
- `GET /api/companies/{companyId}/receivables-payables/invoices?kind=1`
- `POST /api/companies/{companyId}/receivables-payables/allocations`
- `GET /api/companies/{companyId}/receivables-payables/aging?asOf=2026-12-24`

Allocation body:
```json
{ "invoiceId": "GUID", "treasuryTransactionId": "GUID", "amount": 125000 }
```

## Database
In Visual Studio Package Manager Console, select `Ashkan.Accounting.Api` as Default Project:
```powershell
Add-Migration AddInvoiceSettlements
Update-Database
```
Or run `dotnet ef migrations add AddInvoiceSettlements` and `dotnet ef database update` from the backend solution directory.

## Important limitations
- One treasury transaction is allocated to one invoice in this phase; split allocation across multiple invoices and installment schedules are follow-up work.
- Aging currently includes overdue issued/partially-paid invoices. Credit notes/returns and partner-level netting require dedicated business rules before production.
- Stimulsoft files are report shells only; register datasets, parameters, layout, RTL formatting, and viewer binding remain to be completed.
- Build, migration, SQL Server integration tests, and UI end-to-end tests must be run in the target development environment.
