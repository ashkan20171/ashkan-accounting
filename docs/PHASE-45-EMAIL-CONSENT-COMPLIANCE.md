# Phase 45 — Email Consent & Compliance

## Delivered
- Company-scoped consent ledger with purpose, state, source, consent-text version, evidence reference and UTC timestamps.
- Append-only consent audit entries for grant and withdrawal actions.
- CompanyAdmin can record consent and view/search records.
- A company member can withdraw consent for their own account email; CompanyAdmin can process verified requests for another address.
- Marketing consent withdrawal automatically adds a company-scoped `ConsentWithdrawal` suppression if one does not exist.
- Marketing campaign audience preview and creation now require explicit active `Marketing` consent in addition to the existing Email preference and suppression checks.
- React consent management screen in Persian RTL and English LTR.
- SQL migration `backend/database/phase45.sql`.

## API
- `GET /api/companies/{companyId}/email-management/consents?purpose=Marketing&page=1&pageSize=50`
- `POST /api/companies/{companyId}/email-management/consents/grant`
- `POST /api/companies/{companyId}/email-management/consents/withdraw`
- `GET /api/companies/{companyId}/email-management/consents/mine`

Grant payload:
```json
{"email":"user@example.com","purpose":"Marketing","source":"WebsiteSignup","consentVersion":"2026-01","evidenceReference":"signup-record-123"}
```

## Compliance semantics and limitations
- Marketing campaign dispatch now requires active Marketing consent. Existing recipients without explicit consent will no longer be eligible; this is intentional fail-closed behavior.
- Transactional purpose is recorded separately and is not treated as marketing consent.
- This phase does not implement a public one-click unsubscribe token endpoint, double opt-in confirmation workflow, automated data erasure, or legal determination of lawful basis.
- Admin grant endpoint records evidence metadata but cannot independently prove that consent was freely given; use it only after a verifiable consent event.
- CompanyAdmin withdrawal for another address is an administrative action; verify the requester's identity and retain evidence reference in operational procedures.
- A withdrawal creates suppression but does not delete the user's account or historical accounting records.
- Consent history is stored in a separate audit table; no public portal or outbound consent confirmation email is sent in this phase.

## Apply
Run `backend/database/phase45.sql` after `phase44.sql`.

## Validation
Static source checks and ZIP integrity checks only. .NET build, SQL execution, frontend build, API integration tests and browser tests were not run.
