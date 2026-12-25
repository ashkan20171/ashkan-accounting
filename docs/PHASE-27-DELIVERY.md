# Phase 27 — Automated Accounting Orchestration

## Delivered
- Durable company-scoped automation jobs with unique idempotency key.
- Enqueue endpoint validates company bank account and open fiscal year.
- Process endpoint evaluates Phase 26 rules and creates a balanced journal draft plus a `BankAccountingPosting` audit record.
- The generated journal is submitted to the existing journal approval workflow; it is not posted directly to the ledger.
- Failed jobs retain a bounded error message and attempt count. Company admins can retry failed jobs.
- Dashboard aggregates job counts and recent events.
- Stimulsoft starter templates: `BankAutomationJobRegister.mrt`, `BankAutomationFailures.mrt`, `BankAutomationApprovalStatus.mrt`.

## Migration
```powershell
Add-Migration AddBankAccountingAutomationJobs
Update-Database
```

## API
- `GET /api/companies/{companyId}/bank-accounting/automation/jobs`
- `POST /api/companies/{companyId}/bank-accounting/automation/enqueue`
- `POST /api/companies/{companyId}/bank-accounting/automation/jobs/{jobId}/process`
- `POST /api/companies/{companyId}/bank-accounting/automation/jobs/{jobId}/retry` (CompanyAdmin)
- `GET /api/companies/{companyId}/bank-accounting/automation/dashboard`

## Important scope and limitations
- Processing is currently explicitly triggered through the API; no hosted background worker or message broker is included.
- Rule evaluation is deterministic; it is not AI/ML.
- Processing is intended for controlled low-volume use. A distributed worker lease/claim protocol and transactional outbox should be added before concurrent multi-instance production processing.
- A workflow-disabled policy can leave a created draft with a failed job; operators should resolve the policy and inspect the draft before retrying.
- Build, SQL migration, integration tests, and frontend production build were not run.
- MRT files are starter shells requiring Designer data-source binding and layout.
