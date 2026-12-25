# Phase 54 — Enterprise Zero Trust Enforcement

## Delivered

1. **Company IP allowlist enforcement**: `CompanyIpPolicyMiddleware` executes after JWT authentication and before authorization. It reads the policy for the `companyId` route value and denies authenticated company API requests when a non-empty allowlist does not contain the remote IP.
2. **IPv4/IPv6 CIDR matching**: supports exact addresses and CIDR prefixes, including IPv4-mapped IPv6 normalization.
3. **Atomic one-time Step-up consumption**: the consume endpoint now uses a conditional SQL `UPDATE` so two concurrent requests cannot both consume the same unexpired grant.
4. **SQL verification**: `backend/database/phase54.sql` verifies that Phase 53 policy and grant tables exist.
5. **Stimulsoft starter templates**: four report shells are provided in `backend/reports`.

## Important enforcement boundaries

- This phase enforces only the company IP allowlist and atomic single-use semantics of the Step-up consume endpoint.
- It does **not** yet wire Step-up consumption into payment execution, journal posting, payroll finalization, or privacy anonymization. A caller must not treat the standalone consume endpoint as proof that a business operation was protected.
- Idle timeout, maximum session age, and mandatory administrator MFA remain stored policy settings; they are not globally enforced by this phase.
- Trusted-device registration remains an inventory/recognition feature, not an MFA bypass or adaptive-login control.
- The middleware uses `HttpContext.Connection.RemoteIpAddress`. Do not trust arbitrary `X-Forwarded-For` headers. In production, configure ASP.NET Core Forwarded Headers with an explicit trusted proxy/network list before relying on proxy-originated client IPs.
- Empty allowlist means unrestricted network access. A misconfigured allowlist can lock users out; retain a tested administrative recovery path.
- Stimulsoft files are starter shells and require data-source binding and layout completion in Stimulsoft Designer. This phase does not create an audit-event persistence pipeline for every middleware denial.

## Apply and verify

1. Apply `backend/database/phase53.sql` if not already applied.
2. Run `backend/database/phase54.sql` in SQL Server Management Studio. It is a prerequisite verification script and does not change schema.
3. Open the solution in Visual Studio and build the API.
4. Configure company CIDR ranges in Access Governance. Test from both an allowed and a denied network.
5. Test Step-up consumption with two concurrent requests using the same grant; only one should succeed.

## Validation status

Static source checks, XML parsing of report templates, and ZIP integrity are performed for this package. .NET compilation, SQL Server execution, frontend build, live network tests, and integration/E2E tests are not claimed as completed.
