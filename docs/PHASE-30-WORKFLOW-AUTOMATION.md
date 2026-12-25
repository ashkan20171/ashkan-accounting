# Phase 30 — Advanced Workflow & Automation

## Included
- Company-scoped workflow automation rule definitions with JSON condition/action configuration, priority, enable/disable, and human-approval flag.
- Interval-based scheduled automation definitions (TimeSpan format, minimum one minute) and hosted scheduler that emits due events to the outbox.
- Hosted outbox dispatcher with bounded retry attempts, delivery attempt audit records and an internal handler contract.
- Three Stimulsoft starter reports.

## API
- `GET/POST /api/companies/{companyId}/workflow-automation/rules`
- `PATCH /api/companies/{companyId}/workflow-automation/rules/{id}/enabled`
- `GET/POST /api/companies/{companyId}/workflow-automation/schedules`
- `PATCH /api/companies/{companyId}/workflow-automation/schedules/{id}/enabled`

Rule and schedule creation/enabling is CompanyAdmin-only. Listing is available to company members.

## SQL Server migration
From `backend/src/Ashkan.Accounting.Api`:
```powershell
dotnet ef migrations add AddAdvancedWorkflowAutomation
dotnet ef database update
```
Review generated migration and SQL before applying to production.

## Important boundaries
- Rule definitions are persisted and managed; this phase does not yet execute arbitrary configured actions. Action types must be implemented as explicit trusted handlers in a future phase. Human approval defaults to required.
- Schedules use a fixed interval encoded as a .NET TimeSpan, not a cron parser. They emit outbox events; they do not directly post journals or bypass approval.
- The included outbox handler is an internal audit-log consumer only. It does not send email, webhooks, or third-party messages. Register explicit handlers for those integrations.
- Delivery is at-least-once in principle; handlers must be idempotent. The dispatcher claims messages with status updates but does not yet implement a distributed lease/lock timeout or dead-letter requeue UI.
- Stimulsoft MRT files are starter shells and require data-source binding and layout work in Stimulsoft Designer.
- Build, SQL migration, concurrency, and integration tests have not been run in this packaging environment.
