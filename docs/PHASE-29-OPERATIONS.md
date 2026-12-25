# Phase 29 — Enterprise Observability & Audit

## Added
- Durable per-attempt history for background bank-accounting jobs.
- Attempt count increments when the hosted worker starts an execution; outcome and duration are persisted.
- Worker heartbeat rows, including degraded status and last loop error.
- Company-scoped observability endpoint: `GET /api/companies/{companyId}/bank-accounting/automation/observability`.
- Attempt history endpoint: `GET /api/companies/{companyId}/bank-accounting/automation/jobs/{jobId}/attempts`.
- CompanyAdmin-only dead-letter recovery endpoint: `POST /api/companies/{companyId}/bank-accounting/automation/jobs/{jobId}/dead-letter/requeue`.
- Three Stimulsoft starter reports for attempt history, worker heartbeat and queue observability.

## SQL Server migration
Create an EF Core migration from the API project after restoring packages:
`dotnet ef migrations add AddBankAutomationEnterpriseObservability`
`dotnet ef database update`

The migration adds `BankAccountingJobAttempts` and `AutomationWorkerHeartbeats`, and updates the job status enum representation if stored as an integer. Review generated SQL before applying it to production.

## Operational semantics
- Worker heartbeat is refreshed during polling; 30 seconds without a heartbeat is flagged stale by the observability endpoint.
- Heartbeats are process-level indicators, not proof that an individual job is progressing.
- Dead-letter requeue is CompanyAdmin-only and is blocked if a journal has already been generated. Requeue resets the attempt counter and emits an outbox audit event.
- Attempt records are retained; no retention/archival job is included.
- The legacy manual process endpoint remains for compatibility and does not create the same detailed worker attempt telemetry. Prefer the hosted worker.

## Known limitations
- Outbox delivery still requires a configured downstream dispatcher/consumer. This phase records lifecycle events but does not claim that external delivery has occurred.
- There is no heartbeat lease renewal for long-running jobs; Phase 28's three-minute lease remains.
- Worker heartbeat cleanup, attempt retention, alert delivery (email/SMS/webhook), and distributed tracing are not included.
- Stimulsoft MRT files are starter shells and require data-source binding and layout work in Stimulsoft Designer.
