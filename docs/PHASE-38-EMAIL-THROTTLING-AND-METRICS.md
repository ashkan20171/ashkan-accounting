# Phase 38 — Shared SMTP Throttling & Delivery Intelligence

## Delivered
- SQL-backed global send permits shared across API instances.
- Unique `(WindowStartUtc, SlotNumber)` index coordinates concurrent workers.
- Configurable `Email:MaxSendsPerMinute`, default 20 and clamped to 1–600.
- Each Outbox message reserves one permit before SMTP send; the same message reuses its permit on retry.
- When all permits in the current minute are occupied, dispatch is deferred for 65 seconds instead of repeatedly attempting SMTP.
- CompanyAdmin delivery metrics endpoint aggregates EmailDelivery and campaign recipient statuses over a bounded 1–90 day window.
- New Stimulsoft starter report for SMTP rate-limit and delivery operations.

## Configuration
Set the limit with user-secrets:
```powershell
dotnet user-secrets set "Email:MaxSendsPerMinute" "20"
```
The default is 20 messages/minute. Choose a value compatible with your SMTP provider's limits.

## API
- `GET /api/companies/{companyId}/email-management/delivery-metrics?days=30`

## Database
Apply `backend/database/phase38.sql` after Phase 37.

## Important boundaries
- The rate limit is global across all companies and all API instances sharing this database; it is not per-tenant.
- A reserved slot is intentionally not released after a failed SMTP attempt, avoiding rapid retry loops and preserving a conservative cap.
- Slot rows are retained as audit evidence; implement a retention cleanup job before long-term high-volume operation.
- SMTP `Sent` still means server acceptance, not inbox placement.
- Automatic provider bounce/complaint ingestion is not implemented because generic SMTP has no standardized inbound event interface. Integrate a specific provider's signed event webhook in a later provider adapter phase.
- The existing Outbox retry/dead-letter behavior remains; transient and permanent SMTP error classification is not yet provider-aware.
- Build, SQL execution, multi-instance load tests and live SMTP tests were not run.

## Suggested verification
1. Apply Phase 38 SQL in staging.
2. Configure `Email:MaxSendsPerMinute` to a small value such as 2.
3. Queue more than two emails and verify remaining Outbox messages defer until the next UTC minute.
4. Run two API instances against the same SQL Server and verify the combined send permits do not exceed the configured limit.
5. Call delivery-metrics as CompanyAdmin and as a regular member; verify the latter receives 403.
