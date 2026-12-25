using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Ashkan.Accounting.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/companies/{companyId:guid}/privacy-center")]
public sealed class PrivacyCenterController(AccountingDbContext db) : ControllerBase
{
    private async Task<Guid?> Admin(Guid companyId, CancellationToken ct)
    {
        if (!CompanyAccess.TryGetUserId(User, out var userId) ||
            !await CompanyAccess.IsMemberAsync(db, userId, companyId, ct) ||
            !await CompanyAccess.IsCompanyAdminAsync(db, userId, companyId, ct)) return null;
        return userId;
    }

    [HttpGet("overview")]
    public async Task<IActionResult> Overview(Guid companyId, CancellationToken ct)
    {
        if (await Admin(companyId, ct) is null) return NotFound();
        var requests = db.EmailPrivacyRequests.AsNoTracking().Where(x => x.CompanyId == companyId);
        var policies = await db.DataRetentionPolicies.AsNoTracking().Where(x => x.CompanyId == companyId).ToListAsync(ct);
        var policy = policies.SingleOrDefault(x => x.DataCategory == "EmailDelivery");
        var now = DateTime.UtcNow;
        var days = policy?.RetentionDays ?? 365;
        var cutoff = now.AddDays(-days);
        var deliveryQuery = db.EmailDeliveries.AsNoTracking().Where(x => x.CompanyId == companyId);
        var eligible = await deliveryQuery.CountAsync(x => x.CreatedAtUtc < cutoff && x.Recipient != "[ANONYMIZED]", ct);
        var recentExecutions = await db.DataRetentionExecutions.AsNoTracking()
            .Where(x => x.CompanyId == companyId).OrderByDescending(x => x.ExecutedAtUtc).Take(5)
            .Select(x => new { x.Id, x.DataCategory, x.RecordsAnonymized, x.ExecutedAtUtc, x.Operation }).ToListAsync(ct);
        var requestSummary = new
        {
            total = await requests.CountAsync(ct),
            submitted = await requests.CountAsync(x => x.Status == EmailPrivacyRequestStatus.Submitted, ct),
            inReview = await requests.CountAsync(x => x.Status == EmailPrivacyRequestStatus.InReview, ct),
            completed = await requests.CountAsync(x => x.Status == EmailPrivacyRequestStatus.Completed, ct),
            rejected = await requests.CountAsync(x => x.Status == EmailPrivacyRequestStatus.Rejected, ct),
            erasureOpen = await requests.CountAsync(x => x.RequestType == EmailPrivacyRequestType.Erasure &&
                (x.Status == EmailPrivacyRequestStatus.Submitted || x.Status == EmailPrivacyRequestStatus.InReview), ct)
        };
        var consentSummary = new
        {
            grantedMarketing = await db.EmailConsents.CountAsync(x => x.CompanyId == companyId &&
                x.Purpose == "Marketing" && x.Status == EmailConsentStatus.Granted, ct),
            withdrawnMarketing = await db.EmailConsents.CountAsync(x => x.CompanyId == companyId &&
                x.Purpose == "Marketing" && x.Status == EmailConsentStatus.Withdrawn, ct),
            grantedTransactional = await db.EmailConsents.CountAsync(x => x.CompanyId == companyId &&
                x.Purpose == "Transactional" && x.Status == EmailConsentStatus.Granted, ct)
        };
        return Ok(new
        {
            calculatedAtUtc = now,
            privacyRequests = requestSummary,
            consent = consentSummary,
            retention = new
            {
                supportedCategories = new[] { "EmailDelivery" },
                policyExists = policy is not null,
                enabled = policy?.IsEnabled ?? false,
                anonymizationEnabled = policy?.AnonymizeAfterRetention ?? false,
                retentionDays = days,
                cutoffUtc = cutoff,
                eligibleForAnonymization = eligible,
                overdue = policy is not null && policy.IsEnabled && policy.AnonymizeAfterRetention && eligible > 0
            },
            recentExecutions
        });
    }

    [HttpGet("requests")]
    public async Task<IActionResult> Requests(Guid companyId, [FromQuery] string? status = null,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 25, CancellationToken ct = default)
    {
        if (await Admin(companyId, ct) is null) return NotFound();
        page = Math.Clamp(page, 1, 100000); pageSize = Math.Clamp(pageSize, 1, 100);
        var query = db.EmailPrivacyRequests.AsNoTracking().Where(x => x.CompanyId == companyId);
        if (Enum.TryParse<EmailPrivacyRequestStatus>(status, true, out var parsed))
            query = query.Where(x => x.Status == parsed);
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.SubmittedAtUtc).Skip((page-1)*pageSize).Take(pageSize)
            .Select(x => new { x.Id, x.RequesterEmail, type = x.RequestType.ToString(),
                status = x.Status.ToString(), x.SubmittedAtUtc, x.ResolvedAtUtc, x.ResolutionNote }).ToListAsync(ct);
        return Ok(new { page, pageSize, total, items });
    }
}
