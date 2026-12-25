# Phase 63 — Automated Incident SLA & Escalation Engine

## Delivered
- Hosted SLA monitor runs once per minute.
- Company-scoped SLA policy with warning lead time, overdue escalation delay, admin notifications and severity auto-escalation toggle.
- In-app warning notification before due date and overdue notification after due date.
- Deduplication per incident and alert type using notification resource references.
- Optional severity escalation after configured overdue delay.
- CompanyAdmin APIs:
  - `GET /api/companies/{companyId}/security-operations/incident-sla/policy`
  - `PUT /api/companies/{companyId}/security-operations/incident-sla/policy`
  - `GET /api/companies/{companyId}/security-operations/incident-sla/overview`
- React incident center extended with SLA metrics and policy controls.
- SQL Server script `backend/database/phase63.sql`.
- Stimulsoft starter reports: `SecurityIncidentSlaOperations.mrt`, `SecurityIncidentEscalationAudit.mrt`, `SecurityIncidentSlaCompliance.mrt`.

## Behavior and limitations
- Monitor polls every 60 seconds; alert timing can therefore be delayed by up to roughly one poll interval plus processing time.
- Alerts are in-app notifications to active CompanyAdmin members, not email/SMS/push.
- Each incident gets at most one due-soon and one overdue notification title; there is no repeat reminder cadence.
- The worker currently runs per API instance without a distributed SQL lease. For multi-replica production deployments, add an atomic claim/lease or SQL application lock before enabling multiple replicas.
- Auto-escalation raises severity by one level when the overdue delay is reached; it does not block accounts, revoke sessions or perform technical containment.
- Policy defaults apply when a company has no saved policy.
- Stimulsoft templates are starter shells and need data-source binding and design completion in Stimulsoft Designer.

## Apply
1. Back up SQL Server.
2. Run `backend/database/phase63.sql` after Phase 62.
3. Build and deploy the API; the hosted SLA worker starts with the API.
4. Configure the policy in Incident Management.
5. Ensure incidents have due dates to participate in SLA monitoring.

## Verification
Static assertions, MRT XML parsing and ZIP integrity were performed. .NET build, SQL execution, frontend build, API integration tests and live scheduler/multi-instance tests were not run.
