# Phase 64 — Distributed SLA Worker Reliability

## Delivered
- Added a SQL Server transaction-owned application lock around each incident SLA processing cycle.
- Multiple API replicas now coordinate the SLA worker; only one replica processes a cycle at a time.
- Added a filtered unique SQL Server index to prevent duplicate per-user SLA notifications for the same incident and alert title, even if a future code path bypasses the worker lock.
- The worker's notifications, incident severity updates and security event writes are committed in the same database transaction.
- Fixed the malformed escaped-newline import block in `frontend/src/App.tsx` that caused Vite/Babel to report `Expecting Unicode escape sequence \\uXXXX`.
- Scanned frontend TypeScript/JavaScript source for escaped-newline import separators; none remain.

## Apply
1. Back up the SQL Server database.
2. Apply `backend/database/phase64.sql` after Phase 63.
3. Deploy the updated API and frontend source.
4. Restart the API instances; the SQL application lock coordinates their SLA worker cycles.

## Operational notes
- This lock uses SQL Server `sp_getapplock` with transaction ownership and zero wait. A replica that cannot acquire the lock skips that cycle and retries on its next interval.
- The filtered unique index can fail to create if duplicate matching SLA notifications already exist. Review and deduplicate existing rows before applying the migration if necessary.
- The worker still uses a one-minute polling interval and processes up to 500 due-dated active incidents per cycle.
- This phase improves worker coordination and notification idempotency; it does not add automated account blocking, session revocation, email/SMS delivery or external SOC integrations.

## Verification
Static assertions, frontend escaped-import scan, MRT XML parsing and ZIP integrity were performed. The Vite build, .NET build, SQL migration execution and multi-replica integration test were not run.
