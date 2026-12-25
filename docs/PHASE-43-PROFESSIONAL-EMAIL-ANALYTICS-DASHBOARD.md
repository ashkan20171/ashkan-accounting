# Phase 43 — Professional Email Analytics Dashboard

## Delivered
- React/TypeScript analytics dashboard wired to Phase 42 company analytics endpoints.
- Persian RTL and English LTR interfaces.
- Responsive KPI cards for total emails, delivery rate, hard-bounce rate and complaint rate.
- Secondary status totals for delivered, soft bounce, failed and pending.
- Interactive time range: 7, 30, 90 and 365 days.
- Daily trend chart, provider comparison chart and campaign performance table.
- Paginated provider event audit with event-type filter.
- Loading, error, empty and refresh states.
- Added navigation entry in both languages: `تحلیل ایمیل` / `Email Analytics`.

## API integration
- `GET /api/companies/{companyId}/email-management/analytics/overview?days={7|30|90|365}`
- `GET /api/companies/{companyId}/email-management/analytics/events?days={days}&page={page}&pageSize=10&eventType={optional}`

## Notes
- Requires CompanyAdmin authorization for the selected company.
- Uses the active company and bearer token from the existing session storage conventions.
- Charts show API aggregates; provider event counts and delivery state totals are not the same metric.
- Build and browser interaction tests were not run because frontend dependencies are not installed in this environment.
