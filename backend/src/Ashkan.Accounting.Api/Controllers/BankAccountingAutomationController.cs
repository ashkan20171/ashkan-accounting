using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Ashkan.Accounting.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController,Authorize,Route("api/companies/{companyId:guid}/bank-accounting/automation")]
public sealed class BankAccountingAutomationController(AccountingDbContext db):ControllerBase
{
    [HttpGet("jobs")]
    public async Task<IActionResult> Jobs(Guid companyId,[FromQuery] BankAccountingJobStatus? status,CancellationToken ct)
    {
        if(!await Member(companyId,ct)) return NotFound();
        var q=db.BankAccountingAutomationJobs.AsNoTracking().Where(x=>x.CompanyId==companyId);
        if(status.HasValue) q=q.Where(x=>x.Status==status.Value);
        return Ok(await q.OrderByDescending(x=>x.CreatedAtUtc).Take(250).ToListAsync(ct));
    }

    [HttpPost("enqueue")]
    public async Task<IActionResult> Enqueue(Guid companyId,EnqueueBankAccountingJobRequest r,CancellationToken ct)
    {
        if(!await Member(companyId,ct)) return NotFound();
        if(string.IsNullOrWhiteSpace(r.IdempotencyKey)||r.IdempotencyKey.Length>120||
           string.IsNullOrWhiteSpace(r.SourceReference)||r.SourceReference.Length>100||
           string.IsNullOrWhiteSpace(r.Description)||r.Description.Length>500||
           r.ForeignAmount<=0||r.BaseAmount<=0||r.CurrencyCode.Length!=3||!Enum.IsDefined(r.EventType))
            return BadRequest(new{message="اطلاعات رویداد یا کلید جلوگیری از تکرار معتبر نیست."});
        var existing=await db.BankAccountingAutomationJobs.SingleOrDefaultAsync(x=>x.CompanyId==companyId&&x.IdempotencyKey==r.IdempotencyKey,ct);
        if(existing is not null) return Ok(new{existing.Id,existing.Status,duplicate=true});
        var bank=await db.BankAccounts.AnyAsync(x=>x.CompanyId==companyId&&x.Id==r.BankAccountId&&x.IsActive,ct);
        var fiscal=await db.FiscalYears.AnyAsync(x=>x.CompanyId==companyId&&x.Id==r.FiscalYearId&&!x.IsClosed&&r.EventDate>=x.StartDate&&r.EventDate<=x.EndDate,ct);
        if(!bank||!fiscal) return BadRequest(new{message="حساب بانکی یا سال مالی معتبر نیست."});
        if(!CompanyAccess.TryGetUserId(User,out var submitterId))return Unauthorized();
        var job=new BankAccountingAutomationJob{CompanyId=companyId,CreatedByUserIdForWorker=submitterId,IdempotencyKey=r.IdempotencyKey.Trim(),EventType=r.EventType,
            SourceReference=r.SourceReference.Trim(),Description=r.Description.Trim(),CurrencyCode=r.CurrencyCode.ToUpperInvariant(),
            ForeignAmount=r.ForeignAmount,BaseAmount=r.BaseAmount,ExchangeRate=r.ExchangeRate,BankAccountId=r.BankAccountId,
            FiscalYearId=r.FiscalYearId,EventDate=r.EventDate};
        db.BankAccountingAutomationJobs.Add(job);
        db.AccountingOutboxMessages.Add(new AccountingOutboxMessage {
            CompanyId=companyId, EventType="BankAccountingJobQueued", AggregateId=job.Id,
            PayloadJson=System.Text.Json.JsonSerializer.Serialize(new { job.Id, job.IdempotencyKey })
        });
        await using(var tx=await db.Database.BeginTransactionAsync(ct))
        {
            try { await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); }
            catch(DbUpdateException) { await tx.RollbackAsync(ct); return Conflict(new{message="رویداد با همین کلید قبلاً ثبت شده است."}); }
        }
        return Accepted(new{job.Id,job.Status,duplicate=false});
    }

    [HttpPost("jobs/{jobId:guid}/process")]
    public async Task<IActionResult> Process(Guid companyId,Guid jobId,CancellationToken ct)
    {
        if(!CompanyAccess.TryGetUserId(User,out var userId)||!await CompanyAccess.IsMemberAsync(db,userId,companyId,ct)) return NotFound();
        var job=await db.BankAccountingAutomationJobs.SingleOrDefaultAsync(x=>x.CompanyId==companyId&&x.Id==jobId,ct);
        if(job is null)return NotFound();
        if(job.Status is BankAccountingJobStatus.DraftCreated or BankAccountingJobStatus.AwaitingApproval)
            return Ok(new{job.Id,job.Status,duplicate=true,job.JournalEntryId,job.WorkflowApprovalId});
        if(job.Status==BankAccountingJobStatus.Processing)return Conflict(new{message="این رویداد در حال پردازش است."});
        job.Status=BankAccountingJobStatus.Processing;job.AttemptCount++;job.LastError=null;job.UpdatedAtUtc=DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        try
        {
            var description=job.Description.ToLowerInvariant();
            var rules=await db.BankAccountingRules.Where(x=>x.CompanyId==companyId&&x.IsEnabled&&x.EventType==job.EventType&&
                x.EffectiveFrom<=job.EventDate&&(x.EffectiveTo==null||x.EffectiveTo>=job.EventDate)&&
                (x.CurrencyCode==null||x.CurrencyCode==job.CurrencyCode)&&
                (x.MinimumAmount==null||x.MinimumAmount<=job.ForeignAmount)&&(x.MaximumAmount==null||x.MaximumAmount>=job.ForeignAmount))
                .OrderBy(x=>x.Priority).ThenBy(x=>x.CreatedAtUtc).ToListAsync(ct);
            var rule=rules.FirstOrDefault(x=>string.IsNullOrWhiteSpace(x.DescriptionContains)||description.Contains(x.DescriptionContains.Trim().ToLowerInvariant()));
            if(rule is null)throw new InvalidOperationException("No active accounting rule matches this event.");
            var accounts=await db.Accounts.Where(x=>x.CompanyId==companyId&&x.IsActive&&x.AllowsPosting&&(x.Id==rule.DebitAccountId||x.Id==rule.CreditAccountId)).Select(x=>x.Id).ToListAsync(ct);
            if(accounts.Count!=2)throw new InvalidOperationException("Rule accounts are not valid posting accounts.");
            var amount=decimal.Round(job.BaseAmount,4,MidpointRounding.AwayFromZero);
            var journal=new JournalEntry{CompanyId=companyId,FiscalYearId=job.FiscalYearId,EntryDate=job.EventDate,
                Number=$"BA-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid():N}"[..20],Status=JournalEntryStatus.Draft,
                Description=$"Automated bank event {job.EventType} / {job.SourceReference}"};
            journal.Lines.Add(new JournalEntryLine{AccountId=rule.DebitAccountId,Description=job.Description,Debit=amount,Credit=0});
            journal.Lines.Add(new JournalEntryLine{AccountId=rule.CreditAccountId,Description=job.Description,Debit=0,Credit=amount});
            var posting=new BankAccountingPosting{CompanyId=companyId,BankAccountId=job.BankAccountId,FiscalYearId=job.FiscalYearId,
                JournalEntryId=journal.Id,EventType=job.EventType,SourceReference=job.SourceReference,CurrencyCode=job.CurrencyCode,
                ForeignAmount=job.ForeignAmount,BaseAmount=amount,ExchangeRate=job.ExchangeRate,PostingDate=job.EventDate,CreatedByUserId=userId};
            db.JournalEntries.Add(journal);db.BankAccountingPostings.Add(posting);await db.SaveChangesAsync(ct);
            var policy=await db.WorkflowPolicies.AsNoTracking().SingleOrDefaultAsync(x=>x.CompanyId==companyId&&x.DocumentType=="journal",ct);
            if(policy is {IsEnabled:false})throw new InvalidOperationException("Journal workflow is disabled; draft was created but not submitted.");
            var roles=policy is null?new[]{"CompanyAdmin"}:System.Text.Json.JsonSerializer.Deserialize<string[]>(policy.ApprovalRolesJson)??new[]{"CompanyAdmin"};
            if(roles.Length is <1 or >5||roles.Any(x=>x is not("CompanyAdmin" or "Owner" or "Accountant"))||roles.Distinct().Count()!=roles.Length)
                throw new InvalidOperationException("Journal approval policy is invalid.");
            var approval=new WorkflowApproval{CompanyId=companyId,DocumentType="journal",DocumentId=journal.Id,DocumentTitle=journal.Number,SubmittedByUserId=userId};
            for(var i=0;i<roles.Length;i++)approval.Steps.Add(new WorkflowApprovalStep{Sequence=i+1,RequiredRole=roles[i],Status=i==0?ApprovalStepStatus.Pending:ApprovalStepStatus.Waiting,DueAtUtc=i==0?DateTime.UtcNow.AddHours(policy?.StepSlaHours??24):null});
            db.WorkflowApprovals.Add(approval);
            job.MatchedRuleId=rule.Id;job.JournalEntryId=journal.Id;job.WorkflowApprovalId=approval.Id;job.Status=BankAccountingJobStatus.AwaitingApproval;job.UpdatedAtUtc=DateTime.UtcNow;
            await db.SaveChangesAsync(ct);
            return Ok(new{job.Id,job.Status,job.JournalEntryId,job.WorkflowApprovalId,rule.Id,journal.Status});
        }
        catch(Exception ex)
        {
            job.Status=BankAccountingJobStatus.Failed;job.LastError=ex.Message.Length>1000?ex.Message[..1000]:ex.Message;job.UpdatedAtUtc=DateTime.UtcNow;
            await db.SaveChangesAsync(ct);return UnprocessableEntity(new{job.Id,job.Status,message=job.LastError,job.AttemptCount});
        }
    }

    [HttpPost("jobs/{jobId:guid}/retry")]
    public async Task<IActionResult> Retry(Guid companyId,Guid jobId,CancellationToken ct)
    {
        if(!CompanyAccess.TryGetUserId(User,out var uid)||!await CompanyAccess.IsCompanyAdminAsync(db,uid,companyId,ct))return Forbid();
        var job=await db.BankAccountingAutomationJobs.SingleOrDefaultAsync(x=>x.CompanyId==companyId&&x.Id==jobId,ct);
        if(job is null)return NotFound();
        if(job.Status!=BankAccountingJobStatus.Failed)return Conflict(new{message="Only failed jobs can be retried."});
        job.Status=BankAccountingJobStatus.Queued;job.LastError=null;job.NextAttemptAtUtc=DateTime.UtcNow;job.LeaseOwner=null;job.LeaseExpiresAtUtc=null;job.UpdatedAtUtc=DateTime.UtcNow;
        await db.SaveChangesAsync(ct);return Ok(new{job.Id,job.Status});
    }

    [HttpGet("jobs/{jobId:guid}/attempts")]
    public async Task<IActionResult> Attempts(Guid companyId, Guid jobId, CancellationToken ct)
    {
        if (!await Member(companyId, ct)) return NotFound();
        var exists = await db.BankAccountingAutomationJobs.AnyAsync(x => x.CompanyId == companyId && x.Id == jobId, ct);
        if (!exists) return NotFound();
        return Ok(await db.BankAccountingJobAttempts.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.JobId == jobId)
            .OrderBy(x => x.AttemptNumber).ToListAsync(ct));
    }

    [HttpPost("jobs/{jobId:guid}/dead-letter/requeue")]
    public async Task<IActionResult> RequeueDeadLetter(Guid companyId, Guid jobId, CancellationToken ct)
    {
        if (!CompanyAccess.TryGetUserId(User, out var uid) ||
            !await CompanyAccess.IsCompanyAdminAsync(db, uid, companyId, ct)) return Forbid();
        var job = await db.BankAccountingAutomationJobs.SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == jobId, ct);
        if (job is null) return NotFound();
        if (job.Status != BankAccountingJobStatus.DeadLettered) return Conflict(new { message = "Only dead-lettered jobs can be requeued." });
        if (job.JournalEntryId.HasValue) return Conflict(new { message = "A job with a generated journal cannot be requeued." });
        job.Status = BankAccountingJobStatus.Queued;
        job.AttemptCount = 0;
        job.MaxAttempts = Math.Max(job.MaxAttempts, 5);
        job.LastError = null;
        job.DeadLetteredAtUtc = null;
        job.NextAttemptAtUtc = DateTime.UtcNow;
        job.LeaseOwner = null; job.LeaseExpiresAtUtc = null; job.UpdatedAtUtc = DateTime.UtcNow;
        db.AccountingOutboxMessages.Add(new AccountingOutboxMessage {
            CompanyId = companyId, EventType = "BankAccountingJobDeadLetterRequeued", AggregateId = job.Id,
            PayloadJson = System.Text.Json.JsonSerializer.Serialize(new { job.Id, RequeuedBy = uid })
        });
        await db.SaveChangesAsync(ct);
        return Accepted(new { job.Id, job.Status, job.AttemptCount });
    }

    [HttpGet("observability")]
    public async Task<IActionResult> Observability(Guid companyId, CancellationToken ct)
    {
        if (!await Member(companyId, ct)) return NotFound();
        var now = DateTime.UtcNow;
        var jobs = db.BankAccountingAutomationJobs.AsNoTracking().Where(x => x.CompanyId == companyId);
        var heartbeats = await db.AutomationWorkerHeartbeats.AsNoTracking()
            .OrderByDescending(x => x.LastSeenAtUtc).ToListAsync(ct);
        var attempts = db.BankAccountingJobAttempts.AsNoTracking().Where(x => x.CompanyId == companyId);
        var recentAttempts = await attempts.Where(x => x.FinishedAtUtc >= now.AddDays(-7)).ToListAsync(ct);
        return Ok(new {
            queued = await jobs.CountAsync(x => x.Status == BankAccountingJobStatus.Queued, ct),
            processing = await jobs.CountAsync(x => x.Status == BankAccountingJobStatus.Processing, ct),
            deadLettered = await jobs.CountAsync(x => x.Status == BankAccountingJobStatus.DeadLettered, ct),
            oldestQueuedAtUtc = await jobs.Where(x => x.Status == BankAccountingJobStatus.Queued).Select(x => (DateTime?)x.CreatedAtUtc).MinAsync(ct),
            activeLeases = await jobs.CountAsync(x => x.Status == BankAccountingJobStatus.Processing && x.LeaseExpiresAtUtc > now, ct),
            pendingOutbox = await db.AccountingOutboxMessages.CountAsync(x => x.CompanyId == companyId && x.Status == OutboxMessageStatus.Pending, ct),
            attemptsLast7Days = recentAttempts.Count,
            succeededLast7Days = recentAttempts.Count(x => x.Status == BankAccountingAttemptStatus.Succeeded),
            failedLast7Days = recentAttempts.Count(x => x.Status == BankAccountingAttemptStatus.Failed),
            averageDurationMs = recentAttempts.Where(x => x.DurationMilliseconds.HasValue).Select(x => (double?)x.DurationMilliseconds).Average(),
            workers = heartbeats.Select(x => new { x.WorkerId, x.HostName, x.Status, x.LastSeenAtUtc, stale = x.LastSeenAtUtc < now.AddSeconds(-30), x.LastError }).ToList()
        });
    }

    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard(Guid companyId,CancellationToken ct)
    {
        if(!await Member(companyId,ct))return NotFound();
        var q=db.BankAccountingAutomationJobs.AsNoTracking().Where(x=>x.CompanyId==companyId);
        var counts=await q.GroupBy(x=>x.Status).Select(g=>new{status=g.Key,count=g.Count()}).ToListAsync(ct);
        return Ok(new{total=await q.CountAsync(ct),counts,deadLettered=await q.CountAsync(x=>x.Status==BankAccountingJobStatus.DeadLettered,ct),pendingOutbox=await db.AccountingOutboxMessages.CountAsync(x=>x.CompanyId==companyId&&x.Status==OutboxMessageStatus.Pending,ct),recent=await q.OrderByDescending(x=>x.CreatedAtUtc).Take(15).Select(x=>new{x.Id,x.SourceReference,x.EventType,x.Status,x.AttemptCount,x.LastError,x.CreatedAtUtc}).ToListAsync(ct)});
    }
    private Task<bool> Member(Guid id,CancellationToken ct)=>CompanyAccess.TryGetUserId(User,out var uid)?CompanyAccess.IsMemberAsync(db,uid,id,ct):Task.FromResult(false);
}
public sealed record EnqueueBankAccountingJobRequest(string IdempotencyKey,BankAccountingEventType EventType,string SourceReference,string Description,
 string CurrencyCode,decimal ForeignAmount,decimal BaseAmount,decimal? ExchangeRate,Guid BankAccountId,Guid FiscalYearId,DateOnly EventDate);
