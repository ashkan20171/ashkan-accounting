# Phase 50 — Security Monitoring & Risk Intelligence

## Scope
- Adds CompanyAdmin-only security monitoring endpoints over the Phase 49 sensitive-operation approval and audit records.
- Provides a 30-day overview, selectable 1–90 day risk-alert evaluation, and paginated audit-event register.
- Adds deterministic threshold signals: at least three rejected requests in seven days (Medium), expired requests still Pending (Medium), at least five executions in 24 hours (High), and at least five rejection events in 24 hours (High).
- Adds a responsive Persian/English RTL/LTR dashboard with KPIs, severity-coded alerts, and recent audit events.
- Adds Stimulsoft starter reports `SecurityRiskOverview.mrt` and `SecurityAuditEventRegister.mrt`.
- Adds `backend/database/phase50.sql` as a prerequisite/index verifier. No new tables or entities are required.

## API
- `GET /api/companies/{companyId}/security-monitoring/overview`
- `GET /api/companies/{companyId}/security-monitoring/alerts?days=30` (1–90)
- `GET /api/companies/{companyId}/security-monitoring/events?page=1&pageSize=50` (page size 10–100)

All endpoints require an authenticated CompanyAdmin who belongs to the requested company. Unauthorized/non-member access returns 404 to avoid disclosing tenant resources.

## Risk model and limitations
- This phase is a deterministic rules-based signal dashboard, not machine learning or an autonomous threat-detection engine.
- Inputs are limited to `SensitiveOperationApprovals` and `SensitiveOperationAudits` from Phase 49. It does not monitor login attempts, sessions, IP addresses, network activity, API abuse, financial posting anomalies, or every accounting module.
- Alerts are recalculated at request time and are not persisted, acknowledged, assigned, or escalated. Thresholds are fixed in code in this phase.
- A “No configured risk thresholds triggered” result is not proof of security.
- Stimulsoft reports are starter templates; bind the API data sources and finalize bands/layout in Stimulsoft Designer.
- Run `backend/database/phase50.sql` after `phase49.sql`. The script adds missing lookup indexes only and checks prerequisites.
