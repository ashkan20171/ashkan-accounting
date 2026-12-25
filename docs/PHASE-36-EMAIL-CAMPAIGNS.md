# Phase 36 — Scheduled Internal Email Campaigns

## Delivered
- CompanyAdmin/Owner-only campaign audience preview and campaign management.
- Campaign scheduling between 5 minutes and 30 days in the future.
- Audience restricted to active members of the selected company who have explicitly enabled Email notifications.
- Company suppression list is excluded both during preview/creation and again at dispatch.
- Hard cap of 500 recipients per campaign, checked at creation and again by the scheduler.
- Background scheduler polls every 20 seconds and enqueues one transactional Outbox email event per eligible recipient.
- Optional Phase 34 managed template key, resolved by the Phase 35 email handler.
- Campaign cancellation is available only before queueing.
- Three Stimulsoft starter reports.

## API
- `GET /api/companies/{companyId}/email-campaigns/audience-preview`
- `GET /api/companies/{companyId}/email-campaigns`
- `POST /api/companies/{companyId}/email-campaigns`
- `POST /api/companies/{companyId}/email-campaigns/{campaignId}/cancel`

## Request example
```json
{
  "name": "Monthly internal update",
  "subject": "Monthly update",
  "message": "Please review the latest internal update.",
  "language": "en",
  "scheduledAtUtc": "2027-01-05T09:00:00Z",
  "templateKey": null
}
```

## Database setup
Apply `backend/database/phase36.sql` after Phase 34 database changes. This project has accumulated SQL scripts rather than a consolidated EF migration chain in the delivered artifacts; apply scripts in phase order on a backed-up SQL Server database.

## Important boundaries
- This is an internal-member notification feature, not a marketing list or public bulk-mailing system.
- Only opted-in members with active company membership are included; suppressed addresses are excluded.
- Maximum 500 recipients per campaign. No segmentation, external contacts, attachments, open/click tracking, or marketing analytics.
- The scheduler creates Outbox messages transactionally with the campaign status transition. SMTP delivery remains asynchronous through the existing Outbox dispatcher.
- A campaign marked Queued means recipient messages were placed in Outbox; it does not mean they were delivered.
- Unsubscribe is the authenticated preference endpoint from Phase 35. No public one-click token endpoint is included.
- Scheduler is polling-based (20-second interval); multi-instance deployment needs an atomic claim/lease mechanism for campaigns before running multiple scheduler instances.
- Build, SQL execution, SMTP and integration tests were not run.

## Suggested verification
1. Apply Phase 34 and Phase 36 SQL scripts.
2. Ensure at least one company member has Email preference enabled.
3. Preview audience and create a campaign scheduled 5+ minutes ahead.
4. Cancel a scheduled campaign and verify it is not queued.
5. For a test campaign, wait for scheduler execution and inspect generated Outbox messages.
6. Verify suppressed and unsubscribed users do not receive campaign events.
