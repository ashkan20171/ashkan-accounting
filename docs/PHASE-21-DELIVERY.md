# Phase 21 — Workflow SLA & Escalation

## Delivered
- Per-document workflow policy supports a step SLA (1–720 hours), warning lead time, and escalation role (`CompanyAdmin` or `Owner`).
- The active approval step receives a UTC deadline at submission; each next sequential step receives a fresh deadline when activated.
- A hosted `WorkflowSlaMonitor` scans at a configurable interval (`WorkflowSla:ScanIntervalMinutes`, default 5; range 1–60).
- In-app warning notification is sent when a step enters its warning window. On breach, the escalation role receives an in-app notification and the event is written to workflow audit.
- Escalation never approves, rejects, or posts a document automatically.
- SLA overview and role-based performance endpoints are available; Approval Center displays pending, overdue, due-soon and escalated items.
- Stimulsoft starter reports: `WorkflowSlaPerformance.mrt`, `OverdueApprovals.mrt`, `ApproverPerformance.mrt`.

## API
- `GET /api/companies/{companyId}/workflows/sla/overview`
- `GET /api/companies/{companyId}/workflows/sla/performance?from=&to=`
- `PUT /api/companies/{companyId}/workflows/policies` accepts `stepSlaHours`, `warningLeadHours`, `escalationRole`.

## Database migration
```powershell
Add-Migration AddWorkflowSlaEscalation
Update-Database
```

## Configuration
```json
{
  "WorkflowSla": {
    "ScanIntervalMinutes": 5
  }
}
```
The background monitor uses UTC timestamps and in-app notifications. Configure the interval through environment configuration in production. No SMTP, SMS or push provider is configured in this phase.

## Important notes
- Existing pending steps created before this migration have no deadline; they should be reviewed and assigned a due date through a controlled data migration or resubmission policy. New submissions receive deadlines.
- The SLA timer is per active approval step, not a whole-document end-to-end SLA.
- Escalation is one-time per step; repeated escalation tiers and reassignment are not implemented.
- Stimulsoft templates are starter shells and require data binding/layout in Stimulsoft Designer.
- Static source/ZIP checks only. .NET build, SQL Server migration, API integration tests and Vite production build were not run in this environment.
