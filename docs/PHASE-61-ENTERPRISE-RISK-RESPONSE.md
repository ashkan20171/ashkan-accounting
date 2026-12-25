# Phase 61 — Enterprise Risk Management & Incident Response

## Delivered
- CompanyAdmin-managed company risk thresholds.
- Deterministic risk assessment endpoint aggregating failed logins, high-risk login events, unresolved incidents and high-severity security events.
- Configurable thresholds with validation and company-scoped unique policy.
- Audited incident response actions: Acknowledge, Escalate, AssignForReview, ContainmentRecommended, ResolutionReview.
- Escalation raises incident severity to Critical; acknowledgement moves Open incidents to Investigating.
- Action history endpoint and SecurityOperationsEvent audit record.
- SQL Server script: `backend/database/phase61.sql`.
- Stimulsoft starter reports: EnterpriseSecurityRiskAssessment, SecurityRiskPolicyRegister, IncidentResponseActionAudit.

## API
- `GET /api/companies/{companyId}/security-risk/policy`
- `PUT /api/companies/{companyId}/security-risk/policy`
- `GET /api/companies/{companyId}/security-risk/assessment?days=7`
- `POST /api/companies/{companyId}/security-risk/incidents/{incidentId}/actions`
- `GET /api/companies/{companyId}/security-risk/incidents/{incidentId}/actions`

All routes require authenticated CompanyAdmin membership.

## Important boundaries
- Risk score is a deterministic operational heuristic, not AI or proof of compromise.
- `CreateIncidentForCriticalSignals` is stored as policy metadata in this phase; automatic incident creation from assessment findings is not enabled.
- Response actions are audited workflow records. They do not automatically block IPs, disable users, revoke sessions, or execute arbitrary containment commands.
- `AssignForReview` records the intended action and notes; it does not change an assignee field.
- Thresholds should be tuned to the organization's normal activity and reviewed periodically.
- Stimulsoft templates are starter shells and require data-source binding and design completion in Stimulsoft Designer.

## Apply
1. Back up SQL Server.
2. Review and run `backend/database/phase61.sql` after Phase 60.
3. Build and test the API.
4. Configure company thresholds, then call the assessment endpoint.
5. Record incident response actions with clear operator notes.

## Verification
Static source assertions, report XML parsing and ZIP integrity were performed. .NET compilation, SQL Server execution, frontend build, API integration tests and live incident response tests were not run.
