# Phase 49 — Privacy Security & Dual-Control Approval

## Scope
- Adds a company-scoped approval register for `EmailDelivery` anonymization.
- Separates requester, approver and executor; all three must be different CompanyAdmin users.
- Requests capture the retention period, cutoff and eligible-record count. Requests expire after seven days.
- Approval is rejected if the requester attempts self-approval. Execution is blocked if executor matches requester or approver.
- Execution revalidates the policy and requires the eligible record count to exactly match the approved snapshot. It runs in a database transaction and writes the existing retention execution record plus a security audit event.
- The legacy direct `/data-retention/execute` endpoint now returns HTTP 409 and performs no mutation.
- Adds approval and audit APIs plus a bilingual React administration page.
- Adds Stimulsoft starter reports: `SensitiveOperationApprovalRegister.mrt`, `SensitiveOperationAudit.mrt`.

## API
- `GET /api/companies/{companyId}/privacy-security/approvals`
- `POST /api/companies/{companyId}/privacy-security/approvals` body `{ "reason": "..." }`
- `POST /api/companies/{companyId}/privacy-security/approvals/{id}/approve` body `{ "note": "..." }`
- `POST /api/companies/{companyId}/privacy-security/approvals/{id}/reject` body `{ "note": "..." }`
- `POST /api/companies/{companyId}/privacy-security/approvals/{id}/execute`
- `GET /api/companies/{companyId}/privacy-security/audit`

All endpoints require CompanyAdmin membership. Run `backend/database/phase49.sql` after the earlier phase scripts.

## Important security notes
- The audit trail is append-only through this application workflow, not cryptographically immutable. For tamper resistance, use SQL Server permissions that deny UPDATE/DELETE to the application principal, plus protected backups or a separately controlled audit sink.
- Execution is scoped only to EmailDelivery recipient anonymization; it does not erase accounting records or other personal data.
- Three distinct CompanyAdmin accounts are needed to complete the full three-person process.
- The approval snapshot check is intentionally strict; if the eligible count changes, request a new approval.
- This is a technical governance control, not a claim of GDPR/legal compliance.
- Stimulsoft reports are starter templates and still need data-source binding and layout finalization in Stimulsoft Designer.
