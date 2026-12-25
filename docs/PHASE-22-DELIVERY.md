# Phase 22 — Payment Lifecycle & Bank Reconciliation

## Delivered
- Treasury payments now have a lifecycle: Draft, PendingApproval, Approved, Executed, Settled, Cancelled.
- Workflow submission moves a payment to PendingApproval; final approval moves it to Approved.
- Company admins can execute only approved payments and must provide a unique bank execution reference.
- Cancellation is blocked after execution or settlement.
- Bank statement lines can be imported in batches (1–2,000 lines) per active company bank account. Duplicate external references are skipped.
- Statement amounts are signed: positive = receipt, negative = payment.
- Auto-match requires a unique exact match on bank account, date, absolute amount, currency and direction. Ambiguous matches are left unmatched.
- Manual matching requires same company bank account, amount, currency and direction; a payment must be executed before reconciliation.
- Reconciled payments move to Settled. Tenant/company checks are applied to all endpoints.
- UI includes bank account selector, statement-line entry, auto-match, summary KPIs and statement table.
- Stimulsoft starter reports: PaymentLifecycleRegister, BankReconciliationSummary, BankReconciliationExceptions.

## API
- `GET /api/companies/{companyId}/treasury/payments?status=`
- `POST /api/companies/{companyId}/treasury/payments/{paymentId}/execute`
- `POST /api/companies/{companyId}/treasury/payments/{paymentId}/cancel`
- `POST /api/companies/{companyId}/bank-reconciliation/statement-lines/import`
- `GET /api/companies/{companyId}/bank-reconciliation/statement-lines?bankAccountId=&unmatchedOnly=`
- `POST /api/companies/{companyId}/bank-reconciliation/auto-match`
- `POST /api/companies/{companyId}/bank-reconciliation/statement-lines/{lineId}/match`
- `GET /api/companies/{companyId}/bank-reconciliation/summary?bankAccountId=`

## Migration
```powershell
Add-Migration AddPaymentLifecycleAndBankReconciliation
Update-Database
```

## Import format
Import endpoint accepts JSON rows; no CSV/XLSX parser or direct bank API integration is included. Each external reference must be unique within its bank account. Positive amount is an inflow/receipt; negative amount is an outflow/payment.

## Important notes
- This phase records bank execution references; it does not connect to a bank's payment rail or initiate a real transfer.
- Reconciliation uses exact date/amount/currency/direction rules. It does not support tolerance windows, split/combined matching, fees, FX conversion, or opening/closing balance reconciliation.
- The UI supports adding statement rows individually; batch import is available through the API. CSV/XLSX upload UI is deferred.
- Stimulsoft templates are starter shells and require data-source binding and layout in Stimulsoft Designer.
- Static source/ZIP checks only. .NET build, SQL Server migration, API integration tests and Vite production build were not run.
