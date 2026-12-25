# Ashkan Accounting — Phase 3 Delivery

## Scope
- Company profile and accounting preferences (currency, time zone, language, tax and registration fields).
- Branch management with a unique branch code per company and a single head-office flag.
- Fiscal-year creation with overlap validation, one active open fiscal year per company, activation and closing.
- Company membership checks on all company-scoped endpoints.
- Stimulsoft Reports.REACT viewer integration using the official React + ASP.NET Core pattern.

## API routes
- `GET/PUT /api/companies/{companyId}/settings`
- `GET/POST /api/companies/{companyId}/branches`
- `PUT /api/companies/{companyId}/branches/{branchId}`
- `GET/POST /api/companies/{companyId}/fiscal-years`
- `POST /api/companies/{companyId}/fiscal-years/{fiscalYearId}/activate`
- `POST /api/companies/{companyId}/fiscal-years/{fiscalYearId}/close`
- `POST /api/reports/viewer-ticket`, `POST /Viewer/InitViewer`, `POST /Viewer/GetReport`, `POST /Viewer/ViewerEvent`

## Stimulsoft
- Server package: `Stimulsoft.Reports.React` 2026.4.5
- React package: `stimulsoft-viewer-react` 2026.4.5
- Template location: `backend/src/Ashkan.Accounting.Api/Reports/FiscalYearOverview.mrt`
- The ticket endpoint requires JWT authentication and validates company membership plus fiscal-year ownership. It returns a random, short-lived (15-minute) viewer ticket. Stimulsoft React posts form payloads and does not provide the app bearer header in its standard component, so the three viewer actions validate the ticket from the `properties` payload before serving the report. The report template path is fixed server-side; never accept a template path from the browser.
- Set `STIMULSOFT_LICENSE_KEY` as an environment variable for licensed production use. The API loads it at startup. Without a license, Stimulsoft may run in trial mode and apply trial limitations.

## Database migration (Visual Studio Package Manager Console)
The repository does not contain generated migration files. If this is the first database setup, set Default project to `Ashkan.Accounting.Api` and create the initial schema from the current model:

```powershell
Add-Migration InitialAccountingSchema
Update-Database
```

If the Phase 2 schema has already been migrated in your local database, create a new incremental migration instead:

```powershell
Add-Migration AddBranchesCompanySettingsAndFiscalYearLifecycle
Update-Database
```

## Notes
- A `MAIN` head-office branch is created when a company is registered or added.
- Fiscal years are intentionally created by a company administrator because start/end dates depend on the organization's accounting calendar.
- Fiscal-year overlap is rejected, including overlaps with closed periods. Closed years cannot be reactivated.
- Viewer tickets are stored in in-memory cache; a multi-instance production deployment should replace this with a distributed cache such as SQL Server or Redis.
- Branch records are currently company-scoped; accounting documents will receive branch foreign keys in the later journal/inventory phases.
- Build, migration execution, and end-to-end rendering require a local .NET SDK, SQL Server, Node dependencies, and a valid Stimulsoft license. They could not be executed in this environment.

## Request examples
Create a fiscal year (ISO dates in the API contract):

```http
POST /api/companies/{companyId}/fiscal-years
Authorization: Bearer {accessToken}
Content-Type: application/json

{
  "title": "Fiscal Year 2026",
  "startDate": "2026-01-01",
  "endDate": "2026-12-31"
}
```

Activate the created period using `POST /api/companies/{companyId}/fiscal-years/{fiscalYearId}/activate`. For Persian UI workflows, the user-facing Jalali date-entry component will be added in the company administration UI phase; the API stores normalized Gregorian `DateOnly` values.

Create a branch:

```http
POST /api/companies/{companyId}/branches
Authorization: Bearer {accessToken}
Content-Type: application/json

{
  "code": "NORTH",
  "name": "North Branch",
  "address": "",
  "phone": "",
  "isHeadOffice": false,
  "isActive": true
}
```

Only the first Stimulsoft template (Fiscal Year Overview) is enabled in the React report library. Trial Balance, Profit & Loss, and Cash Flow are marked as upcoming until the ledger and cash modules provide verified datasets and dedicated `.mrt` templates.
