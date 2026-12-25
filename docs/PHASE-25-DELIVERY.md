# Ashkan Accounting — Phase 25

## Treasury automatic-accounting foundation

This phase introduces an auditable bank-accounting posting register and an API that creates balanced **draft** journal entries for bank fees, FX gains/losses and reconciliation adjustments.

### API

- `GET /api/companies/{companyId}/bank-accounting/postings?bankAccountId={optional}` — company-scoped posting register, including linked journal number and status.
- `POST /api/companies/{companyId}/bank-accounting/postings` — create a balanced draft journal and its idempotency/audit record.

Request example:

```json
{
  "bankAccountId": "<bank-account-guid>",
  "fiscalYearId": "<fiscal-year-guid>",
  "eventType": 1,
  "sourceReference": "BANK-FEE-2026-0001",
  "postingDate": "2026-12-25",
  "currencyCode": "EUR",
  "amount": 12.50,
  "baseAmount": 13.75,
  "exchangeRate": 1.10,
  "debitAccountId": "<expense-or-loss-account-guid>",
  "creditAccountId": "<bank-or-clearing-account-guid>",
  "description": "Monthly bank fee",
  "baseCurrencyCode": "USD"
}
```

Event types: `1=BankFee`, `2=FxGain`, `3=FxLoss`, `4=ReconciliationAdjustment`.

### Controls

- Company membership, active bank account, open fiscal year and posting-date range are validated.
- Both ledger accounts must be active, company-owned and posting-enabled.
- Draft journal lines are balanced using the base-currency amount.
- Unique `(CompanyId, EventType, SourceReference)` index prevents duplicate source-event posting.
- Journal entry remains `Draft`; existing workflow approval and journal posting controls remain authoritative. This endpoint does not bypass approval or post directly to the ledger.
- Foreign amount, currency, rate and base amount are retained for audit.

### Migration

Run in Visual Studio Package Manager Console:

```powershell
Add-Migration AddBankAccountingPostingRegister
Update-Database
```

### Stimulsoft starter templates

- `BankAccountingPostingRegister.mrt`
- `BankFeeAndCharges.mrt`
- `ForeignExchangeDifferences.mrt`

Bind data sources and finalize layout in Stimulsoft Designer before production reporting.

### Scope and limitations

This is a controlled journal-draft generation foundation, not a fully autonomous accounting engine. Users must select the correct debit/credit accounts and provide a reviewed base amount/rate. It does not yet infer FX gain/loss from historical carrying values, post bank fees directly from imported statement lines, create automatic rules per bank/account, or reconcile suspense accounts automatically. The `BankAccount.LedgerAccountId` mapping is not yet used to derive accounts. No bank-provider connection is included.
