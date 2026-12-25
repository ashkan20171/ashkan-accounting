# Phase 56 — Advanced Threat Detection & Security Response

## Delivered
- Company-scoped configurable detection rules for repeated failed logins.
- Supported rule type: `FailedLoginBurst`, grouped by source IP over a configurable time window.
- Admin-triggered evaluation creates `SecurityOperationsEvents` and linked `SecurityIncidents`.
- Evaluation run history and rule enable/disable APIs.
- SQL Server script and four Stimulsoft starter reports.

## API
- `GET /api/companies/{companyId}/security-detection/rules`
- `POST /api/companies/{companyId}/security-detection/rules`
- `PATCH /api/companies/{companyId}/security-detection/rules/{ruleId}`
- `POST /api/companies/{companyId}/security-detection/evaluate`
- `GET /api/companies/{companyId}/security-detection/runs`

Example rule:
```json
{
  "name": "Repeated failed logins",
  "ruleType": "FailedLoginBurst",
  "threshold": 5,
  "windowMinutes": 15,
  "severity": "High",
  "isEnabled": true
}
```

## Response and safety boundaries
- Evaluation is manually triggered by a CompanyAdmin; there is no background scheduler in this phase.
- Detection is deterministic threshold logic, not machine learning or proof of account compromise.
- The rule groups failed login events by IP address. It does not yet correlate device, geo-velocity, user-agent or successful sign-ins.
- Response is incident creation only. No account lockout, session revocation, IP blocking, email/SMS delivery or external SIEM/SOAR action is automatically performed.
- Repeated manual evaluations can create multiple signal events; incidents are linked uniquely per source event, not deduplicated across evaluation runs.
- Ensure LoginSecurityEvents and Phase 55 tables exist before applying this phase.

## Apply and verify
1. Apply `backend/database/phase56.sql` after `phase55.sql`.
2. Build the solution in Visual Studio.
3. Create a CompanyAdmin detection rule.
4. Trigger evaluation and inspect detection runs, security events and incidents.
5. Verify non-admin members receive 403.

## Validation
Static source checks, MRT XML parsing and ZIP integrity are checked. .NET build, SQL Server execution, frontend build and API integration tests are not claimed as run.
