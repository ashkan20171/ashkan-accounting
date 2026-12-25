# Phase 20 — Workflow Notifications, Policies & Audit

## Delivered
- Company-scoped in-app notifications for workflow submission, next approval step and final outcome.
- Personal notification inbox (latest 100) and mark-as-read endpoint.
- Company admin workflow policy configuration per document type with ordered approval roles and enable/disable flag.
- Workflow audit events for submission, decisions and completion/rejection.
- Approval Center UI extended with notifications and policy configuration.
- Stimulsoft starter reports: WorkflowNotificationRegister, WorkflowPolicyRegister, WorkflowAuditTrailDetailed.

## API
Base: `/api/companies/{companyId}/workflows`
- `GET /notifications?unreadOnly=true|false`
- `POST /notifications/{notificationId}/read`
- `GET /policies`
- `PUT /policies` with `{ "documentType":"journal", "approvalRoles":["Accountant","CompanyAdmin"], "isEnabled":true }`
- `GET /audit?approvalId={optional-guid}` (latest 500 events)

Policy roles are ordered and limited to `Accountant`, `CompanyAdmin`, `Owner`; one to five steps. When submit does not provide explicit `approvalRoles`, the enabled company policy is used. If no policy exists, CompanyAdmin remains the default.

## Migration
```powershell
Add-Migration AddWorkflowNotificationsPoliciesAndAudit
Update-Database
```

## Security and delivery boundaries
- Notifications are in-app only. No SMTP, email, push, SMS or external delivery provider is configured.
- Policy changes are restricted to CompanyAdmin/Owner and scoped to the active company.
- Notifications can only be read/marked by their owner.
- Audit endpoint is company-scoped; events are append-only through the exposed API (no update/delete endpoints).
- The workflow policy endpoint currently stores one policy per document type per company.
- Stimulsoft files are starter shells and require data-source binding and layout work in Stimulsoft Designer.
- Runtime builds, SQL Server migration and integration tests were not run.
