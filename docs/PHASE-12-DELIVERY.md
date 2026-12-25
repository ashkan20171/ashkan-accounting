# Ashkan Accounting — Phase 12: HR & Payroll

## Included
- Company-scoped employee register and employment contracts.
- Configurable earning/deduction components with fixed or percentage-of-base calculation.
- Payroll periods constrained to an open fiscal year.
- Payroll calculation snapshots, approval workflow and payslip data endpoint.
- Persian/English responsive payroll workspace entry in React navigation.
- Stimulsoft starter templates: `PayrollSummary.mrt`, `PayrollPayslip.mrt`, `EmployeeRegister.mrt`.

## API
Base route: `/api/companies/{companyId}/payroll`
- `GET/POST employees`
- `POST contracts`
- `GET/POST components`
- `GET/POST runs`
- `POST runs/{runId}/calculate`
- `POST runs/{runId}/approve` (CompanyAdmin/Owner only)
- `GET runs/{runId}/payslips`

Component kind: `1=Earning`, `2=Deduction`; calculation type: `1=Fixed`, `2=PercentageOfBase`.
Percentage values are limited to 0..100. Net pay cannot be negative. Percentage results round to 4 decimal places.

## Database migration
Package Manager Console:
```powershell
Add-Migration AddPayrollManagement
Update-Database
```
CLI:
```bash
dotnet ef migrations add AddPayrollManagement --project src/Ashkan.Accounting.Api
dotnet ef database update --project src/Ashkan.Accounting.Api
```

## Limitations
- These are configurable calculation building blocks, not a statutory tax, social insurance, pension or labor-law engine. Configure jurisdiction-specific rules with qualified review before production use.
- Current calculation applies active contracts/components over the period; no partial-month proration, attendance/overtime inputs, loans/advances, journal posting or treasury payouts yet.
- `.mrt` files are starter placeholders; they must be designed and bound to the returned data in Stimulsoft Designer before production use.
- No .NET build, SQL Server migration, API integration test or frontend dependency build was run. ZIP integrity and source-level consistency checks only.
