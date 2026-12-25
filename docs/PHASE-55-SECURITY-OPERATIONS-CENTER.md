# Phase 55 — Enterprise Security Operations Center

## Delivered
- Persistent security operations event store and company-scoped incident register.
- Phase 54 IP policy denials now create `CompanyIpPolicyDenied` events with company, authenticated user (when available), IP, path, severity and timestamp.
- CompanyAdmin APIs for operational overview, paginated event review, incident creation, incident assignment/status updates and resolution.
- Duplicate incident prevention when an incident references an already-linked source event.
- SQL Server schema script and four Stimulsoft starter reports.

## API
- `GET /api/companies/{companyId}/security-operations/overview?days=30`
- `GET /api/companies/{companyId}/security-operations/events?page=1&pageSize=50&severity=High`
- `GET /api/companies/{companyId}/security-operations/incidents?status=Open`
- `POST /api/companies/{companyId}/security-operations/incidents`
- `PATCH /api/companies/{companyId}/security-operations/incidents/{incidentId}`

Incident status values: `Open`, `Investigating`, `Resolved`; severity: `Low`, `Medium`, `High`, `Critical`.

## Important scope limits
- The overview aggregates the existing login-intelligence events plus the new operations events; the events endpoint currently lists only `SecurityOperationsEvents`.
- Automatic incident creation, alert delivery, real-time streaming, SIEM/SOAR integration, scheduled compliance checks and retention/archival jobs are not included.
- In this phase, automatic event ingestion is wired to IP-policy denials only. Other authentication and sensitive-operation event sources require explicit instrumentation.
- The API exposes administrative workflows; no new frontend SOC dashboard is included in this package.
- This is an operational audit foundation, not a certification of ISO 27001, SOC 2, GDPR or other compliance.

## Apply and verify
1. Apply `backend/database/phase55.sql` after the prior phase scripts.
2. Build the solution in Visual Studio.
3. Test IP allowlist denial and verify the event appears in the company events API.
4. Create an incident linked to an event, assign it, move it to Investigating and then Resolved.
5. Confirm non-admin company members receive 403.

## Validation
Static source checks, MRT XML parsing and ZIP integrity are checked for this package. .NET build, SQL Server execution, frontend build and API integration tests are not claimed as run.
