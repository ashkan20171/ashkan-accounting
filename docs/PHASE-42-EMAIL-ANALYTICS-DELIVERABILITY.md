# Phase 42 — Email Analytics & Deliverability Intelligence

## Delivered
- CompanyAdmin-only analytics API:
  - `GET /api/companies/{companyId}/email-management/analytics/overview?days=30`
  - `GET /api/companies/{companyId}/email-management/analytics/events?days=30&page=1&pageSize=50&eventType=bounce`
- Overview aggregates delivery statuses, provider events, daily trend, provider comparison and campaign-recipient performance.
- Calculates delivered, hard bounce, soft bounce, complaint and failure percentages against terminal sent/failed outcomes.
- Event audit is filterable and paginated.
- Date window constrained to 1–365 days; page size constrained to 100.
- SQL indexes added for delivery, provider-event and campaign-recipient analytics queries.
- Stimulsoft starter report: `EmailDeliverabilityAnalytics.mrt`.
- Corrected an inherited EF Core mapping defect where Provider and ProviderMessageId were incorrectly configured on EmailCampaignRecipient rather than EmailDelivery. The properties remain mapped on EmailDelivery only.

## API example
```http
GET /api/companies/{companyId}/email-management/analytics/overview?days=30
Authorization: Bearer <token>
```

## Metric interpretation
- Delivered rate = Delivered / (Sent + Delivered + Bounced + Complained + SoftBounced + Failed).
- Hard/soft bounce and complaint rates use the same terminal denominator.
- Pending items are excluded from the denominator.
- Daily chart groups on UTC calendar dates, not the user's local timezone.
- Campaign statistics use campaign recipient ledger statuses (Sent, Failed, Suppressed), which are not identical to provider-confirmed Delivered states.
- Provider event counts are event counts, not unique recipient counts; one recipient may generate multiple event types.

## Database
Apply `backend/database/phase42.sql` after `phase41.sql`.

## Limitations
- No front-end dashboard widgets were added in this phase; endpoints and report data contract are ready for UI integration.
- Campaign analytics are limited to the latest 20 campaign groups in the requested period.
- Build, SQL execution, performance/load tests and real provider event validation were not run.
- The MRT file is a starter shell; bind the API datasets and complete layout in Stimulsoft Designer.
