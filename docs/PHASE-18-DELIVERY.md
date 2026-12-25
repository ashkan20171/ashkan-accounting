# Phase 18 — Workflow & Approval Management

## Delivered
- Company-scoped workflow requests for journal, invoice, payment, payroll and budget document references.
- Sequential approval steps with required membership roles: CompanyAdmin, Owner or Accountant.
- Current-step inbox, approve/reject actions, required rejection reason, decision actor/time/comment.
- Approval history endpoints and bilingual React approval center.
- Stimulsoft starter reports: PendingApprovals, ApprovalHistory, WorkflowAuditTrail.

## API
Base: `/api/companies/{companyId}/workflows`
- `GET /inbox` — pending items and whether current user has the required role.
- `GET /` — company workflow history.
- `GET /{approvalId}` — request and ordered step details.
- `POST /submit` — `{ documentType, documentId, documentTitle, approvalRoles }`
- `POST /{approvalId}/approve` — `{ comment }`
- `POST /{approvalId}/reject` — `{ comment }`

Allowed document types: `journal`, `invoice`, `payment`, `payroll`, `budget`.
Allowed approval roles: `CompanyAdmin`, `Owner`, `Accountant` (maximum five sequential steps).

## Database migration
```powershell
Add-Migration AddWorkflowApprovalManagement
Update-Database
```

## Important boundaries
- This phase creates a generic approval register; it does not yet change the status of the underlying journal, invoice, payment, payroll or budget record.
- Approval completion is not the same as ledger posting, payment execution or payroll payout.
- Submission currently validates the document reference format and company membership, but does not yet verify the referenced record exists and belongs to the company. Integrate document-specific validators before production use.
- No email/push notification delivery or configurable visual workflow designer is included yet.
- MRT files are starter shells; bind data sources and design layouts in Stimulsoft Designer.
- Runtime builds, SQL Server migration and integration tests were not run in this environment.
