# Ashkan Accounting — Phase 4

## Double-entry accounting foundation

This phase introduces company-scoped chart of accounts and journal-entry APIs.

### Account endpoints
- `GET /api/companies/{companyId}/accounts?includeInactive=false`
- `POST /api/companies/{companyId}/accounts`
- `PUT /api/companies/{companyId}/accounts/{accountId}`

Account codes are unique per company. The hierarchy is Group → General → Subsidiary → Detail. Only detail accounts may be marked `AllowsPosting`. Parent and child accounts must belong to the same company and share the same account type.

### Journal endpoints
- `GET /api/companies/{companyId}/journal-entries?fiscalYearId={id}`
- `GET /api/companies/{companyId}/journal-entries/{entryId}`
- `POST /api/companies/{companyId}/journal-entries` — creates a draft.
- `PUT /api/companies/{companyId}/journal-entries/{entryId}` — draft only.
- `POST /api/companies/{companyId}/journal-entries/{entryId}/post` — validates and posts.
- `POST /api/companies/{companyId}/journal-entries/{entryId}/reverse` — creates a reversing entry; does not edit posted lines.

### Accounting invariants
- Amounts use `decimal(19,4)` in SQL Server.
- Every journal line must have exactly one positive side (debit or credit).
- A journal must contain at least two lines and total debit must equal total credit and be greater than zero.
- Accounts must be active, postable and owned by the selected company.
- Entry date must be within its fiscal year; closed fiscal years reject posting.
- Posted entries cannot be edited. Reversal is represented by a separate opposite entry.
- All reads and writes are company-scoped and require an active company membership. Account setup is restricted to company administrators.

### Stimulsoft
`Reports/TrialBalance.mrt` is a starter report definition. A production trial-balance report requires an aggregated TrialBalance data source from posted journal lines. Do not bind it to draft entries. Stimulsoft licensing and runtime compatibility must be verified against the licensed package version before deployment.

### Database migration
From the repository root:

```powershell
cd backend
 dotnet ef migrations add AddDoubleEntryAccounting
 dotnet ef database update
```

If the solution already contains an equivalent migration, inspect it before creating another one. The Account, JournalEntry and JournalEntryLine entity sets existed in the prior phase schema; this phase adds the journal-line account index and API workflows. Confirm the generated migration reflects only the intended schema delta.

### Important limitations in this phase
- Official journal numbering uses a serializable transaction and a count-based sequence; for high-concurrency production use, replace it with a dedicated SQL Server sequence or locked numbering table.
- Approval workflow, period locks, cost centers, dimensions, opening balances and financial statements are later phases.
- Run build, migrations and integration tests on the target .NET SDK and SQL Server before production use.

### Example journal draft payload

```json
{
  "fiscalYearId": "00000000-0000-0000-0000-000000000000",
  "entryDate": "2026-03-21",
  "description": "Opening cash entry",
  "lines": [
    { "accountId": "00000000-0000-0000-0000-000000000001", "description": "Cash", "debit": 100000, "credit": 0 },
    { "accountId": "00000000-0000-0000-0000-000000000002", "description": "Capital", "debit": 0, "credit": 100000 }
  ]
}
```

Replace the sample IDs with real company-scoped fiscal-year and postable account IDs. Amounts are decimal JSON numbers and must use the company's configured currency unit.
