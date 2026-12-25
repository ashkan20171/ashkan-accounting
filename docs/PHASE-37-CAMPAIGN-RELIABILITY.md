# Phase 37 — Campaign Dispatch Reliability & Recipient Intelligence

## Delivered
- Atomic database claim of due campaigns using conditional `ExecuteUpdateAsync`.
- Worker ownership and three-minute campaign lease; expired leases are recovered after worker restart/crash.
- Dispatch attempt counter with a five-claim ceiling.
- Per-recipient campaign ledger tied to each generated Outbox message.
- Recipient statuses: Queued, Sending, Sent, Failed, Suppressed.
- Per-recipient attempt count, completion timestamp and last error.
- CompanyAdmin-only recipient list with status filter and pagination.
- CompanyAdmin-only campaign summary grouped by recipient status.
- Outbox email handler updates recipient ledger at suppression, send and failure boundaries.
- Campaign queue creation and recipient ledger rows are committed in one database transaction.

## API additions
- `GET /api/companies/{companyId}/email-campaigns/{campaignId}/recipients?status=Failed&page=1&pageSize=25`
- `GET /api/companies/{companyId}/email-campaigns/{campaignId}/summary`

## Database
Apply `backend/database/phase37.sql` after Phase 36.

## Operational notes
- Atomic claim prevents two scheduler instances from claiming the same Scheduled campaign.
- The scheduler lease is three minutes; recovery is based on expiry. A single campaign dispatch is bounded to 500 recipients.
- SMTP delivery remains at-least-once: if the SMTP server accepts a message and the process crashes before persistence, a retry can duplicate it.
- Failed individual Outbox messages continue through the existing Outbox retry/dead-letter policy.
- Campaign-level status Queued means recipients were placed in Outbox; it does not mean all recipients were delivered.
- This phase adds audit/visibility but does not yet add SMTP provider rate limiting or distributed rate coordination.
- Build, SQL execution, multi-instance stress tests and live SMTP tests were not run.

## Suggested verification
1. Apply Phase 37 SQL in staging after Phase 36.
2. Run two API instances against the same SQL Server and schedule one due campaign; verify only one instance claims it.
3. Stop a worker after claim and verify lease recovery after expiry.
4. Verify recipient ledger statuses against controlled SMTP success/failure/suppression cases.
5. Verify non-admin members receive 403 for recipient and summary endpoints.
