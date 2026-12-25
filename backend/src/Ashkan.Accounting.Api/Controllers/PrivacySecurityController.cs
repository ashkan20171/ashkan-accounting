using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Ashkan.Accounting.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/companies/{companyId:guid}/privacy-security")]
public sealed class PrivacySecurityController(AccountingDbContext db) : ControllerBase
{
    private async Task<Guid?> Admin(Guid companyId, CancellationToken ct)
    {
        if (!CompanyAccess.TryGetUserId(User, out var id) || !await CompanyAccess.IsMemberAsync(db,id,companyId,ct) || !await CompanyAccess.IsCompanyAdminAsync(db,id,companyId,ct)) return null;
        return id;
    }
    private void Audit(Guid companyId, Guid approvalId, Guid actor, string type, string details) => db.SensitiveOperationAudits.Add(new SensitiveOperationAudit { CompanyId=companyId, ApprovalId=approvalId, ActorUserId=actor, EventType=type, Details=details });

    [HttpGet("approvals")]
    public async Task<IActionResult> List(Guid companyId, CancellationToken ct)
    {
        if (await Admin(companyId,ct) is null) return NotFound();
        var rows=await db.SensitiveOperationApprovals.AsNoTracking().Where(x=>x.CompanyId==companyId).OrderByDescending(x=>x.RequestedAtUtc).Take(200).ToListAsync(ct);
        return Ok(rows);
    }
    [HttpGet("audit")]
    public async Task<IActionResult> AuditTrail(Guid companyId, CancellationToken ct)
    {
        if (await Admin(companyId,ct) is null) return NotFound();
        return Ok(await db.SensitiveOperationAudits.AsNoTracking().Where(x=>x.CompanyId==companyId).OrderByDescending(x=>x.OccurredAtUtc).Take(500).ToListAsync(ct));
    }
    [HttpPost("approvals")]
    public async Task<IActionResult> Request(Guid companyId,[FromBody] RequestApproval body,CancellationToken ct)
    {
        var actor=await Admin(companyId,ct); if(actor is null)return NotFound();
        var policy=await db.DataRetentionPolicies.SingleOrDefaultAsync(x=>x.CompanyId==companyId&&x.DataCategory=="EmailDelivery",ct);
        if(policy is null||!policy.IsEnabled||!policy.AnonymizeAfterRetention)return Conflict(new{message="An enabled EmailDelivery anonymization policy is required."});
        var cutoff=DateTime.UtcNow.AddDays(-policy.RetentionDays);
        var count=await db.EmailDeliveries.CountAsync(x=>x.CompanyId==companyId&&x.CreatedAtUtc<cutoff&&x.Recipient!="[ANONYMIZED]",ct);
        if(count==0)return Conflict(new{message="There are no eligible records."});
        if(string.IsNullOrWhiteSpace(body.Reason)||body.Reason.Trim().Length<10||body.Reason.Length>1000)return BadRequest(new{message="Provide a reason of 10–1000 characters."});
        var item=new SensitiveOperationApproval{CompanyId=companyId,RequestedByUserId=actor.Value,CutoffUtc=cutoff,RetentionDaysSnapshot=policy.RetentionDays,EligibleRecordsSnapshot=count,Reason=body.Reason.Trim(),ExpiresAtUtc=DateTime.UtcNow.AddDays(7)};
        db.SensitiveOperationApprovals.Add(item); Audit(companyId,item.Id,actor.Value,"Requested",$"EmailDelivery anonymization requested; eligible={count}; retentionDays={policy.RetentionDays}.");
        await db.SaveChangesAsync(ct); return Ok(item);
    }
    [HttpPost("approvals/{id:guid}/approve")]
    public async Task<IActionResult> Approve(Guid companyId,Guid id,[FromBody] Decision body,CancellationToken ct)
    {
        var actor=await Admin(companyId,ct);if(actor is null)return NotFound();
        var item=await db.SensitiveOperationApprovals.SingleOrDefaultAsync(x=>x.CompanyId==companyId&&x.Id==id,ct);if(item is null)return NotFound();
        if(item.Status!="Pending"||item.ExpiresAtUtc<=DateTime.UtcNow)return Conflict(new{message="Approval is not pending or has expired."});
        if(item.RequestedByUserId==actor)return Conflict(new{message="Requester cannot approve their own operation."});
        item.Status="Approved";item.ApprovedByUserId=actor;item.ApprovedAtUtc=DateTime.UtcNow;item.DecisionNote=body.Note;Audit(companyId,id,actor.Value,"Approved",body.Note??"Approved.");await db.SaveChangesAsync(ct);return Ok(item);
    }
    [HttpPost("approvals/{id:guid}/reject")]
    public async Task<IActionResult> Reject(Guid companyId,Guid id,[FromBody] Decision body,CancellationToken ct)
    {
        var actor=await Admin(companyId,ct);if(actor is null)return NotFound();
        var item=await db.SensitiveOperationApprovals.SingleOrDefaultAsync(x=>x.CompanyId==companyId&&x.Id==id,ct);if(item is null)return NotFound();
        if(item.Status!="Pending")return Conflict(new{message="Only pending requests can be rejected."});
        if(item.RequestedByUserId==actor)return Conflict(new{message="Requester cannot decide their own operation."});
        item.Status="Rejected";item.RejectedByUserId=actor;item.RejectedAtUtc=DateTime.UtcNow;item.DecisionNote=body.Note;Audit(companyId,id,actor.Value,"Rejected",body.Note??"Rejected.");await db.SaveChangesAsync(ct);return Ok(item);
    }
    [HttpPost("approvals/{id:guid}/execute")]
    public async Task<IActionResult> Execute(Guid companyId,Guid id,CancellationToken ct)
    {
        var actor=await Admin(companyId,ct);if(actor is null)return NotFound();
        await using var tx=await db.Database.BeginTransactionAsync(ct);
        var item=await db.SensitiveOperationApprovals.SingleOrDefaultAsync(x=>x.CompanyId==companyId&&x.Id==id,ct);if(item is null)return NotFound();
        if(item.Status!="Approved"||item.ExpiresAtUtc<=DateTime.UtcNow)return Conflict(new{message="Only a valid approved request can execute."});
        if(item.RequestedByUserId==actor||item.ApprovedByUserId==actor)return Conflict(new{message="Executor must be different from requester and approver."});
        var policy=await db.DataRetentionPolicies.SingleOrDefaultAsync(x=>x.CompanyId==companyId&&x.DataCategory=="EmailDelivery",ct);
        if(policy is null||!policy.IsEnabled||!policy.AnonymizeAfterRetention||policy.RetentionDays!=item.RetentionDaysSnapshot)return Conflict(new{message="Retention policy changed; submit a new approval."});
        var rows=await db.EmailDeliveries.Where(x=>x.CompanyId==companyId&&x.CreatedAtUtc<item.CutoffUtc&&x.Recipient!="[ANONYMIZED]").ToListAsync(ct);
        if(rows.Count!=item.EligibleRecordsSnapshot)return Conflict(new{message="Eligible record count changed since approval; submit a new request."});
        foreach(var row in rows){row.Recipient="[ANONYMIZED]";row.ProviderMessageId=null;row.LastError=null;}
        db.DataRetentionExecutions.Add(new DataRetentionExecution{CompanyId=companyId,DataCategory="EmailDelivery",CutoffUtc=item.CutoffUtc,RecordsAnonymized=rows.Count,ExecutedByUserId=actor.Value,Operation="AnonymizeEmailRecipient"});
        item.Status="Executed";item.ExecutedByUserId=actor;item.ExecutedAtUtc=DateTime.UtcNow;Audit(companyId,id,actor.Value,"Executed",$"Anonymized {rows.Count} email delivery records.");
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return Ok(new{approvalId=id,recordsAnonymized=rows.Count,executedAtUtc=item.ExecutedAtUtc,status=item.Status});
    }
    public sealed record RequestApproval(string Reason);
    public sealed record Decision(string? Note);
}
