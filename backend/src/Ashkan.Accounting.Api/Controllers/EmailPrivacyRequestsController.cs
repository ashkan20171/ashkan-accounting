using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Ashkan.Accounting.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/companies/{companyId:guid}/privacy-requests")]
public sealed class EmailPrivacyRequestsController(AccountingDbContext db) : ControllerBase
{
    private async Task<(Guid UserId, bool IsAdmin)?> Access(Guid companyId, CancellationToken ct)
    {
        if (!CompanyAccess.TryGetUserId(User, out var userId) ||
            !await CompanyAccess.IsMemberAsync(db, userId, companyId, ct)) return null;
        return (userId, await CompanyAccess.IsCompanyAdminAsync(db, userId, companyId, ct));
    }

    [HttpPost]
    public async Task<IActionResult> Submit(Guid companyId, [FromBody] SubmitPrivacyRequest request, CancellationToken ct)
    {
        var access = await Access(companyId, ct);
        if (access is null) return NotFound();
        if (!Enum.TryParse<EmailPrivacyRequestType>(request.Type, true, out var type) ||
            string.IsNullOrWhiteSpace(request.Details) || request.Details.Length > 2000)
            return BadRequest(new { message = "Request type or details are invalid." });

        var user = await db.Users.Where(x => x.Id == access.Value.UserId)
            .Select(x => new { x.Email }).SingleOrDefaultAsync(ct);
        if (user?.Email is null) return Conflict(new { message = "Your account has no email address." });
        var open = await db.EmailPrivacyRequests.AnyAsync(x => x.CompanyId == companyId &&
            x.RequesterUserId == access.Value.UserId && x.RequestType == type &&
            (x.Status == EmailPrivacyRequestStatus.Submitted || x.Status == EmailPrivacyRequestStatus.InReview), ct);
        if (open) return Conflict(new { message = "An open request of this type already exists." });

        var item = new EmailPrivacyRequest { CompanyId = companyId, RequesterUserId = access.Value.UserId,
            RequesterEmail = user.Email.Trim().ToLowerInvariant(), RequestType = type,
            Details = request.Details.Trim(), SubmittedAtUtc = DateTime.UtcNow };
        db.EmailPrivacyRequests.Add(item);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Mine), new { companyId }, new { item.Id, type = item.RequestType.ToString(), status = item.Status.ToString(), item.SubmittedAtUtc });
    }

    [HttpGet("mine")]
    public async Task<IActionResult> Mine(Guid companyId, CancellationToken ct)
    {
        var access = await Access(companyId, ct);
        if (access is null) return NotFound();
        var rows = await db.EmailPrivacyRequests.AsNoTracking().Where(x =>
            x.CompanyId == companyId && x.RequesterUserId == access.Value.UserId)
            .OrderByDescending(x => x.SubmittedAtUtc).Take(100)
            .Select(x => new { x.Id, type = x.RequestType.ToString(), status = x.Status.ToString(),
                x.Details, x.ResolutionNote, x.SubmittedAtUtc, x.ResolvedAtUtc }).ToListAsync(ct);
        return Ok(rows);
    }

    [HttpGet]
    public async Task<IActionResult> List(Guid companyId, [FromQuery] string? status = null,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 25, CancellationToken ct = default)
    {
        var access = await Access(companyId, ct);
        if (access is null) return NotFound();
        if (!access.Value.IsAdmin) return Forbid();
        page = Math.Clamp(page, 1, 100000); pageSize = Math.Clamp(pageSize, 1, 100);
        var query = db.EmailPrivacyRequests.AsNoTracking().Where(x => x.CompanyId == companyId);
        if (Enum.TryParse<EmailPrivacyRequestStatus>(status, true, out var parsed))
            query = query.Where(x => x.Status == parsed);
        var total = await query.CountAsync(ct);
        var rows = await query.OrderByDescending(x => x.SubmittedAtUtc).Skip((page-1)*pageSize).Take(pageSize)
            .Select(x => new { x.Id, x.RequesterEmail, type = x.RequestType.ToString(), status = x.Status.ToString(),
                x.Details, x.ResolutionNote, x.SubmittedAtUtc, x.ResolvedAtUtc, x.ResolvedByUserId })
            .ToListAsync(ct);
        return Ok(new { page, pageSize, total, items = rows });
    }

    [HttpPost("{requestId:guid}/review")]
    public async Task<IActionResult> Review(Guid companyId, Guid requestId, [FromBody] ReviewPrivacyRequest request, CancellationToken ct)
    {
        var access = await Access(companyId, ct);
        if (access is null) return NotFound();
        if (!access.Value.IsAdmin) return Forbid();
        var item = await db.EmailPrivacyRequests.SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == requestId, ct);
        if (item is null) return NotFound();
        if (item.Status is EmailPrivacyRequestStatus.Completed or EmailPrivacyRequestStatus.Rejected)
            return Conflict(new { message = "This request has already been resolved." });
        if (request.Status is not ("InReview" or "Completed" or "Rejected") ||
            (request.Note?.Length ?? 0) > 2000)
            return BadRequest(new { message = "Review status or note is invalid." });
        if (request.Status == "InReview")
        {
            item.Status = EmailPrivacyRequestStatus.InReview;
        }
        else
        {
            if (string.IsNullOrWhiteSpace(request.Note))
                return BadRequest(new { message = "A resolution note is required." });
            item.Status = request.Status == "Completed" ? EmailPrivacyRequestStatus.Completed : EmailPrivacyRequestStatus.Rejected;
            item.ResolvedAtUtc = DateTime.UtcNow;
            item.ResolvedByUserId = access.Value.UserId;
        }
        item.ResolutionNote = string.IsNullOrWhiteSpace(request.Note) ? item.ResolutionNote : request.Note.Trim();
        await db.SaveChangesAsync(ct);
        return Ok(new { item.Id, status = item.Status.ToString(), item.ResolvedAtUtc });
    }

    public sealed record SubmitPrivacyRequest(string Type, string Details);
    public sealed record ReviewPrivacyRequest(string Status, string? Note);
}
