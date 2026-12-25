# Phase 28 — Background Processing & Enterprise Reliability

## Delivered
- Hosted background worker polls durable queued jobs.
- Atomic conditional claim with worker ID and expiring lease to reduce duplicate concurrent processing.
- Expired processing leases are recovered after worker restart/crash.
- Transactional enqueue writes the automation job and an outbox message in the same SQL transaction.
- Worker generates journal draft, posting audit row, and approval workflow; no direct ledger posting.
- Exponential retry delay; after max attempts the job moves to `DeadLettered`.
- Dashboard includes dead-letter and pending-outbox counts.
- Stimulsoft starter reports: `BankAutomationQueueOperations.mrt`, `BankAutomationDeadLetter.mrt`, `BankAutomationWorkerHealth.mrt`.

## Migration
```powershell
Add-Migration AddBankAccountingBackgroundReliability
Update-Database
```

## Configuration
Worker is registered as an ASP.NET Core hosted service. It polls every 3 seconds when idle, uses a 3-minute lease, and defaults to 5 attempts. SQL Server is the durable queue store; no external broker is required.

## Important implementation notes
- Outbox rows are persisted transactionally with enqueue and an outcome event is written after successful processing. A separate generic outbox dispatcher/consumer and retention policy remain future work; the worker currently polls the durable jobs table directly.
- Atomic conditional update is used for claims. Lease renewal during a long-running job is not implemented; increase lease duration or add heartbeat before processing workloads that may exceed 3 minutes.
- The legacy manual process endpoint remains available for compatibility; do not invoke it concurrently with the hosted worker on the same queued job.
- Retry is exponential and capped at one hour. Failed jobs become dead-lettered after five attempts; an operator workflow to requeue dead letters is a future enhancement.
- Build, SQL migration, integration/load tests, and frontend production build were not run.
- MRT files are starter shells requiring Designer data-source binding and layout.
