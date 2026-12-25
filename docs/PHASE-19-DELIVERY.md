# Phase 19 — Document-specific Workflow Integration

## Delivered
- Workflow submission now resolves the real target record within the selected company; cross-company or missing document IDs are rejected.
- Supported document types: journal, invoice, payment (treasury payment transaction), payroll run and budget.
- Submission status gates:
  - Journal: Draft -> PendingApproval.
  - Invoice: Draft -> PendingApproval.
  - Payroll: Calculated -> PendingApproval.
  - Budget: must already be Submitted.
  - Payment: transaction must exist and be a Payment; this phase records approval but does not execute or post payment.
- Final approval synchronizes Journal -> Approved, Invoice -> Approved, Payroll -> Approved and Budget -> Approved.
- Rejection returns journal/invoice to Draft and payroll to Calculated; budget returns to Draft so it can be corrected and submitted again.
- Journal posting and invoice issuance now require prior workflow approval.
- Legacy direct one-click approval endpoints for payroll and budgets are disabled to prevent bypassing configured approval steps.

## API
Same workflow endpoints as Phase 18:
`POST /api/companies/{companyId}/workflows/submit`
```json
{ "documentType": "journal|invoice|payment|payroll|budget", "documentId": "GUID", "documentTitle": "Document title", "approvalRoles": ["Accountant", "CompanyAdmin"] }
```
Approval roles are sequential; rejection requires a comment.

## Migration
```powershell
Add-Migration IntegrateDocumentApprovalStates
Update-Database
```
This phase appends enum values to invoice and payroll statuses; existing numeric values are preserved.

## Boundaries / follow-up
- Treasury payments currently have no dedicated lifecycle status field; workflow approval records the approval outcome only. It does not mark a payment as paid, create bank instructions or post a journal entry.
- Budget rejection is stored in workflow history and returns the budget to Draft for correction.
- Document mutation endpoints should be audited individually to ensure every mutation is blocked while approval is pending or after approval, not just the main edit/post/issue routes.
- Notification delivery is not implemented; the existing inbox is the in-app pending queue.
- Stimulsoft templates remain starter templates requiring data binding in Stimulsoft Designer.
- .NET build, SQL Server migration and API integration tests were not run.
