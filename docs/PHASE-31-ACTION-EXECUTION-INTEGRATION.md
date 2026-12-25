# Phase 31 — Workflow Action Execution & Integration Hub

## Added
- Outbox dispatcher now atomically claims messages using a Processing state and a two-minute lease.
- Expired Processing leases are recovered; retries use exponential backoff and stop after five attempts in DeadLettered state.
- Per-handler delivery attempts are recorded.
- `WorkflowAutomationActionHandler` evaluates enabled company rules for matching event types and executes the allow-listed `NotifyCompanyAdmins` action.
- Notification action uses JSON equality conditions and deduplicates notifications by company, recipient, outbox message and title.
- Company members can inspect outbox messages and delivery attempts; CompanyAdmin can requeue dead-lettered messages.
- Three Stimulsoft starter reports.

## API
- `GET /api/companies/{companyId}/workflow-automation/outbox`
- `GET /api/companies/{companyId}/workflow-automation/outbox/{id}/attempts`
- `POST /api/companies/{companyId}/workflow-automation/outbox/{id}/requeue` (CompanyAdmin only)

## Rule configuration example
- `TriggerEvent`: `BankAccountingJobQueued`
- `ActionType`: `NotifyCompanyAdmins`
- `ConditionJson`: `{}`
- `ActionConfigJson`: `{"title":"Automation event","message":"A new accounting automation job was queued."}`

Condition properties are matched against top-level JSON payload properties by string representation. This is intentionally a small deterministic equality matcher, not a general expression language.

## SQL Server migration
From `backend/src/Ashkan.Accounting.Api`:
```powershell
dotnet ef migrations add AddWorkflowActionExecutionAndOutboxLeases
dotnet ef database update
```
Review migration SQL before production application.

## Safety and limitations
- Only `NotifyCompanyAdmins` is executable. Unsupported action types are logged and skipped; arbitrary code, SQL, shell commands and arbitrary URLs are never executed.
- `RequiresHumanApproval` remains metadata for future approval-aware action types; this notification action does not approve or post accounting documents.
- Outbox processing is at-least-once. Notifications are deduplicated, but any future external handler must implement idempotency.
- Handler execution can exceed the two-minute lease; a lease renewal mechanism and distributed concurrency tests are still required for long-running integrations.
- AuditLog handler is diagnostic logging only, not a durable external integration.
- Stimulsoft MRT files are starter shells and require data-source binding and design in Stimulsoft Designer.
- Build, database migration, and integration tests have not been run in this packaging environment.
