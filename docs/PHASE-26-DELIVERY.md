# Phase 26 — Rule-Based Accounting Automation

- Company-scoped accounting rules: event type, optional description substring, currency, amount range, priority, effective dates and enabled state.
- Create/update/list API under `/api/companies/{companyId}/bank-accounting/rules`.
- Preview endpoint deterministically selects the first eligible rule by priority and creation time, then returns validated debit/credit account details.
- Accounts must belong to the company, be active and allow posting.
- Preview explicitly returns `requiresHumanApproval=true` and `journalCreated=false`. No automatic journal creation or ledger posting occurs in this phase.
- Matching uses case-insensitive substring matching; it is deterministic, not AI/ML.
- Company membership is checked; finer role-based authorization is still required before production rollout.

## Migration
```powershell
Add-Migration AddBankAccountingRules
Update-Database
```

## Preview example
`POST /api/companies/{companyId}/bank-accounting/rules/preview`
```json
{ "eventType": 1, "description": "Monthly bank fee", "currencyCode": "EUR", "amount": 12.5, "eventDate": "2026-12-01" }
```

Stimulsoft starter templates: `BankAccountingRules.mrt`, `BankRuleEvaluationAudit.mrt`, `BankAutoPostingControl.mrt`. Bind data sources and complete layouts in Stimulsoft Designer. .NET build, SQL migration, API tests and frontend production build were not run.
