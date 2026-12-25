# Phase 57 — Automated Security Operations & SOC Dashboard API

## Delivered
- Hosted security detection worker evaluates enabled `FailedLoginBurst` rules every two minutes.
- Detection creates a security event and incident, then sends in-app notifications to active CompanyAdmin members.
- Six-hour active-incident suppression prevents repeated notifications for the same source IP/title while an incident remains unresolved.
- New company-admin dashboard API aggregates event totals, daily event series, open incident severity and latest incidents.
- Phase 57 SQL script verifies prerequisites; no new schema is introduced.
- Four Stimulsoft starter reports.

## API
- `GET /api/companies/{companyId}/security-operations/dashboard?days=30`
- Existing Phase 56 rule management and evaluation APIs remain available.
- Existing in-app notification inbox can display category `security`.

## Safety boundaries
- Only failed-login bursts grouped by source IP are automatically evaluated.
- Automatic response is limited to creating an incident and notifying CompanyAdmin users. No account lockout, refresh-token revocation, IP blocking or payment/journal action is performed.
- The worker is hosted per API instance. The six-hour incident suppression reduces duplicates but is not a distributed atomic scheduler lease; multi-instance deployments should add SQL-backed worker leasing/unique signal keys before enabling multiple replicas.
- The dashboard API is delivered; a dedicated visual React SOC dashboard is not included in this phase.
- Notifications are in-app only; email/SMS/push delivery is not triggered here.
- The two-minute interval is fixed in code for this release.
- Detection is deterministic threshold logic, not AI or proof of compromise.

## Apply and verify
1. Apply `backend/database/phase57.sql` after Phase 55 and 56 scripts. It verifies dependencies and changes no schema.
2. Build the solution in Visual Studio.
3. Enable a `FailedLoginBurst` rule and ensure login security events are being recorded.
4. Keep the API running for at least one scheduler interval; inspect detection runs, incidents and the security notification inbox.
5. Call `GET .../security-operations/dashboard?days=30` as CompanyAdmin.

## Validation
Static source checks, MRT XML parsing and ZIP integrity are checked. .NET compilation, SQL Server execution, live scheduler behavior, frontend build and integration/E2E tests are not claimed as run.
