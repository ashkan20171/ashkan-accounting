# Phase 23 — Smart Bank Reconciliation & Import

## Delivered
- CSV and XLSX import endpoint (`.csv`/`.xlsx`) with a 10 MB limit and 2,000-row cap.
- Required columns: `date`, `reference`, `amount`; optional: `description`, `currency`. Dates and numeric amounts are parsed invariantly.
- Duplicate statement references are skipped per company bank account.
- Reconciliation suggestions support configurable amount tolerance and date window (0–10 days).
- Deterministic candidate confidence scores rank amount/date proximity; these are heuristics, not a connected AI model.
- Grouped matching supports one statement line to up to 10 treasury transactions, validates company/bank/direction/currency and aggregate amount tolerance, and persists every link in `BankStatementMatchLinks`.
- Single and grouped matching remain user-confirmed; no silent matching from suggestions.
- New Stimulsoft starter reports: SmartReconciliationSuggestions, BankImportValidation, GroupedBankMatches.

## API
- `POST /api/companies/{companyId}/bank-reconciliation/statement-lines/import-file` (multipart: `bankAccountId`, `file`)
- `GET /api/companies/{companyId}/bank-reconciliation/suggestions?bankAccountId=&amountTolerance=&dateWindowDays=`
- `POST /api/companies/{companyId}/bank-reconciliation/statement-lines/{lineId}/match-group`
- Existing exact-match and manual-match endpoints remain available.

## File format
CSV/XLSX header names are case-insensitive: `date`, `reference`, `amount`, optional `description`, `currency`. CSV should use comma separators and invariant date/number formats. Each imported file is limited to 2,000 data rows and 10 MB. Existing statement references are skipped as duplicates.

## Migration
```powershell
Add-Migration AddGroupedBankReconciliationLinks
Update-Database
```

## Important notes
- Add ClosedXML package restore (`ClosedXML 0.104.2`) when restoring the solution.
- Suggestions use deterministic scoring and candidate/group heuristics; no external AI service is configured.
- Grouped matching persists all member transaction IDs in a link table; `MatchedTreasuryTransactionId` remains the primary transaction for compatibility with prior phases.
- Import validation is fail-fast for malformed rows; it does not persist a separate import batch/error log.
- Bank feed integrations, split statement-line allocation (one transaction to multiple statement lines), fee handling, FX, fuzzy reference matching and automated matching remain future work.
- Stimulsoft templates are starter shells and need data binding/layout in Stimulsoft Designer.
- Static checks only. .NET build, NuGet restore, SQL migration, API tests and Vite production build were not run.
