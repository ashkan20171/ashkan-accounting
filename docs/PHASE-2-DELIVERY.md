# Phase 2 — Identity, Access & Company Foundation

## Implemented
- ASP.NET Core Identity with GUID user/role keys and password policy.
- JWT access tokens (short-lived) and rotating opaque refresh tokens stored as SHA-256 hashes.
- Register first user + first company as CompanyAdmin; login; refresh; logout/revoke; current-user endpoint; active company context in token responses.
- Company membership model with unique user/company membership and company-scoped role claim.
- Authenticated company listing and company creation.
- Company switching endpoint and company-scoped member administration (list members, update role, activate/deactivate membership).
- React login/register experience, Persian/English toggle, responsive layout, API integration, session-scoped token storage and logout.
- Dashboard is now gated behind successful API authentication.

## Configure secrets (required)
Do not put the JWT signing secret in appsettings or source control. From the API project directory:

```powershell
dotnet user-secrets init
dotnet user-secrets set "Jwt:Secret" "REPLACE-WITH-A-RANDOM-SECRET-AT-LEAST-32-BYTES"
dotnet user-secrets set "ConnectionStrings:Accounting" "Server=(localdb)\MSSQLLocalDB;Database=AshkanAccounting;Trusted_Connection=True;TrustServerCertificate=True"
```

Alternatively set `Jwt__Secret` and `ConnectionStrings__Accounting` environment variables.

## Database migration (Visual Studio Package Manager Console)
Set `Ashkan.Accounting.Api` as Default project, then run:

```powershell
Add-Migration AddIdentityAndCompanyMemberships
Update-Database
```

Or CLI:

```bash
dotnet ef migrations add AddIdentityAndCompanyMemberships
dotnet ef database update
```

## Run
1. Start SQL Server.
2. Configure secrets as above.
3. Run API project in Visual Studio (Development profile).
4. Copy `frontend/.env.example` to `frontend/.env` and set `VITE_API_URL` to the API URL.
5. Run `npm install` and `npm run dev` in `frontend`.
6. Register the first user and company.

## API routes
- `POST /api/auth/register` — create first user and first company
- `POST /api/auth/login` — authenticate; returns company choices if more than one exists
- `POST /api/auth/refresh` — rotate refresh token
- `POST /api/auth/switch-company` — issue a company-scoped token set
- `POST /api/auth/logout` — revoke supplied refresh token
- `GET /api/auth/me` — current user and company memberships
- `GET /api/companies` — current user's active companies
- `POST /api/companies` — create company and assign CompanyAdmin membership
- `GET /api/company-members` — list members for active company (CompanyAdmin only)
- `POST /api/company-members` — add an existing Ashkan account to the active company (CompanyAdmin only; email invitations are not included yet)
- `PATCH /api/company-members/{userId}/role` — change company role (CompanyAdmin only)
- `PATCH /api/company-members/{userId}/status` — activate/deactivate membership (CompanyAdmin only)

## Security notes / boundaries
- Refresh tokens are opaque, random, stored only as SHA-256 hashes, and rotated on use.
- Access token signing secret is mandatory and must be provided outside source control.
- Registration currently creates a company administrator; email verification, password reset delivery, MFA, invitations, granular permission matrix, and admin user management are planned follow-ups.
- The frontend keeps tokens in `sessionStorage` for this development stage. For production, move refresh-token handling to Secure, HttpOnly, SameSite cookies and add a strict CSP.
- Company membership is enforced when issuing company-scoped JWTs; all future company-owned endpoints must additionally filter by the validated `company_id` claim and never trust a client-supplied tenant id.
- The dashboard still contains Phase 1 demo data and is not connected to posted ledger transactions.

## Validation status
The project files and configuration were reviewed and updated, but this environment does not provide the .NET SDK or npm package installation access. Build, migration, and end-to-end execution must be verified on the target Windows/Visual Studio environment.
