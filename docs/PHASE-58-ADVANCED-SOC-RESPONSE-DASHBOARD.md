# Phase 58 — Advanced SOC Dashboard & Incident Response

## Delivered
- Dedicated bilingual React Security Operations Center page with KPI cards, daily event trend, severity labels, incident filters and incident status actions.
- CompanyAdmin dashboard API consumption: `GET /api/companies/{companyId}/security-operations/dashboard?days=30`.
- Incident updates from the UI to the existing incident PATCH API.
- Scheduled detection worker now takes a SQL Server transaction-owned application lock (`sp_getapplock`) so only one API replica runs the scheduled detection cycle at a time.
- CompanyAdmin endpoint to revoke refresh sessions for a specific active company member, with explicit confirmation and a security audit event.
- Phase 58 SQL prerequisite verifier and four Stimulsoft starter reports.

## APIs
- `GET /api/companies/{companyId}/security-operations/dashboard?days=30`
- `POST /api/companies/{companyId}/security-operations/users/{targetUserId}/revoke-sessions` body `{"confirm":true}`
- Existing incident list/update endpoints remain in use by the UI.

## Important boundaries
- Session revocation invalidates refresh tokens only. Existing access JWTs remain valid until expiry (typically up to the configured access-token lifetime).
- Revocation is company-scoped and affects refresh-token records with matching `CompanyId`. If legacy sessions have a null company ID, this endpoint will not revoke those records.
- The worker lock is SQL Server-specific and transaction-owned. A lock conflict causes that cycle to exit via a logged worker exception; the next scheduled cycle retries.
- The dashboard polls on page load/filter changes/manual refresh; it does not use SignalR or push streaming.
- The incident UI updates status but does not yet expose assignment editor or arbitrary resolution-note editing.
- Automatic response does not block IPs, lock user accounts or revoke sessions on its own. Session revocation is a deliberate administrator action.
- No new schema is introduced in Phase 58. The SQL script verifies prerequisites.
- Stimulsoft templates are starter shells and need data binding/layout work in Stimulsoft Designer.

## Apply and verify
1. Apply Phase 55, 56 and 57 SQL scripts first.
2. Run `backend/database/phase58.sql` to verify required tables.
3. Build the solution in Visual Studio and run the frontend with the existing npm scripts.
4. Sign in as CompanyAdmin, open Security Operations, verify dashboard KPIs and update an incident.
5. Call the revoke-sessions API with `confirm:true` for a test member and verify their refresh sessions are revoked. Check that existing access JWTs may remain valid until expiration.

## Validation
Static source checks, MRT XML parsing and ZIP integrity are checked. .NET compilation, SQL Server execution, frontend build, browser testing and multi-instance runtime tests are not claimed as run.
