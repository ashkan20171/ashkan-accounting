using System.Text.Json;
using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Workflow;

public interface IBankAccountingJobProcessor { Task ProcessAsync(Guid jobId,string leaseOwner,CancellationToken ct); }

public sealed class BankAccountingJobProcessor(AccountingDbContext db,ILogger<BankAccountingJobProcessor> logger) : IBankAccountingJobProcessor
{
    public async Task ProcessAsync(Guid jobId,string leaseOwner,CancellationToken ct)
    {
        var job=await db.BankAccountingAutomationJobs.SingleOrDefaultAsync(x=>x.Id==jobId && x.Status==BankAccountingJobStatus.Processing && x.LeaseOwner==leaseOwner,ct);
        if(job is null)return;
        var attempt = new BankAccountingJobAttempt
        {
            CompanyId = job.CompanyId, JobId = job.Id, AttemptNumber = job.AttemptCount + 1,
            WorkerId = leaseOwner, Status = BankAccountingAttemptStatus.Started, StartedAtUtc = DateTime.UtcNow
        };
        job.AttemptCount++;
        db.BankAccountingJobAttempts.Add(attempt);
        await db.SaveChangesAsync(ct);
        try
        {
            if(job.JournalEntryId.HasValue)
            {
                job.Status=BankAccountingJobStatus.AwaitingApproval;job.LeaseOwner=null;job.LeaseExpiresAtUtc=null;
                attempt.Status=BankAccountingAttemptStatus.Succeeded;attempt.FinishedAtUtc=DateTime.UtcNow;
                attempt.DurationMilliseconds=(long)(attempt.FinishedAtUtc.Value-attempt.StartedAtUtc).TotalMilliseconds;
                await db.SaveChangesAsync(ct);return;
            }
            var desc=job.Description.ToLowerInvariant();
            var rules=await db.BankAccountingRules.Where(x=>x.CompanyId==job.CompanyId&&x.IsEnabled&&x.EventType==job.EventType&&
                x.EffectiveFrom<=job.EventDate&&(x.EffectiveTo==null||x.EffectiveTo>=job.EventDate)&&
                (x.CurrencyCode==null||x.CurrencyCode==job.CurrencyCode)&&
                (x.MinimumAmount==null||x.MinimumAmount<=job.ForeignAmount)&&(x.MaximumAmount==null||x.MaximumAmount>=job.ForeignAmount))
                .OrderBy(x=>x.Priority).ThenBy(x=>x.CreatedAtUtc).ToListAsync(ct);
            var rule=rules.FirstOrDefault(x=>string.IsNullOrWhiteSpace(x.DescriptionContains)||desc.Contains(x.DescriptionContains.Trim().ToLowerInvariant()));
            if(rule is null)throw new InvalidOperationException("No active accounting rule matches this event.");
            var accountCount=await db.Accounts.CountAsync(x=>x.CompanyId==job.CompanyId&&x.IsActive&&x.AllowsPosting&&(x.Id==rule.DebitAccountId||x.Id==rule.CreditAccountId),ct);
            if(accountCount!=2)throw new InvalidOperationException("Rule accounts are not valid posting accounts.");
            var amount=decimal.Round(job.BaseAmount,4,MidpointRounding.AwayFromZero);
            var journal=new JournalEntry{CompanyId=job.CompanyId,FiscalYearId=job.FiscalYearId,EntryDate=job.EventDate,
                Number=$"BA-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid():N}"[..20],Status=JournalEntryStatus.Draft,
                Description=$"Automated bank event {job.EventType} / {job.SourceReference}"};
            journal.Lines.Add(new JournalEntryLine{AccountId=rule.DebitAccountId,Description=job.Description,Debit=amount,Credit=0});
            journal.Lines.Add(new JournalEntryLine{AccountId=rule.CreditAccountId,Description=job.Description,Debit=0,Credit=amount});
            var posting=new BankAccountingPosting{CompanyId=job.CompanyId,BankAccountId=job.BankAccountId,FiscalYearId=job.FiscalYearId,
                JournalEntryId=journal.Id,EventType=job.EventType,SourceReference=job.SourceReference,CurrencyCode=job.CurrencyCode,
                ForeignAmount=job.ForeignAmount,BaseAmount=amount,ExchangeRate=job.ExchangeRate,PostingDate=job.EventDate,
                CreatedByUserId=job.CreatedByUserIdForWorker};
            var policy=await db.WorkflowPolicies.AsNoTracking().SingleOrDefaultAsync(x=>x.CompanyId==job.CompanyId&&x.DocumentType=="journal",ct);
            if(policy is {IsEnabled:false})throw new InvalidOperationException("Journal workflow is disabled.");
            var roles=policy is null?new[]{"CompanyAdmin"}:JsonSerializer.Deserialize<string[]>(policy.ApprovalRolesJson)??new[]{"CompanyAdmin"};
            if(roles.Length is <1 or >5||roles.Any(x=>x is not("CompanyAdmin" or "Owner" or "Accountant"))||roles.Distinct().Count()!=roles.Length)
                throw new InvalidOperationException("Journal approval policy is invalid.");
            var approval=new WorkflowApproval{CompanyId=job.CompanyId,DocumentType="journal",DocumentId=journal.Id,DocumentTitle=journal.Number,SubmittedByUserId=job.CreatedByUserIdForWorker};
            for(var i=0;i<roles.Length;i++)approval.Steps.Add(new WorkflowApprovalStep{Sequence=i+1,RequiredRole=roles[i],Status=i==0?ApprovalStepStatus.Pending:ApprovalStepStatus.Waiting,DueAtUtc=i==0?DateTime.UtcNow.AddHours(policy?.StepSlaHours??24):null});
            await using var tx=await db.Database.BeginTransactionAsync(ct);
            db.JournalEntries.Add(journal);db.BankAccountingPostings.Add(posting);db.WorkflowApprovals.Add(approval);
            job.MatchedRuleId=rule.Id;job.JournalEntryId=journal.Id;job.WorkflowApprovalId=approval.Id;
            job.Status=BankAccountingJobStatus.AwaitingApproval;job.CompletedAtUtc=DateTime.UtcNow;
            job.LeaseOwner=null;job.LeaseExpiresAtUtc=null;job.UpdatedAtUtc=DateTime.UtcNow;
            attempt.Status=BankAccountingAttemptStatus.Succeeded;attempt.FinishedAtUtc=DateTime.UtcNow;
            attempt.DurationMilliseconds=(long)(attempt.FinishedAtUtc.Value-attempt.StartedAtUtc).TotalMilliseconds;
            await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);
            await db.AccountingOutboxMessages.AddAsync(new AccountingOutboxMessage{CompanyId=job.CompanyId,EventType="BankAccountingJobAwaitingApproval",AggregateId=job.Id,
                PayloadJson=JsonSerializer.Serialize(new{job.Id,job.JournalEntryId,job.WorkflowApprovalId})},ct);
            await db.SaveChangesAsync(ct);
        }
        catch(Exception ex)
        {
            logger.LogError(ex,"Bank accounting job {JobId} failed.",job.Id);
            attempt.Status=BankAccountingAttemptStatus.Failed;attempt.FinishedAtUtc=DateTime.UtcNow;
            attempt.DurationMilliseconds=(long)(attempt.FinishedAtUtc.Value-attempt.StartedAtUtc).TotalMilliseconds;
            attempt.ErrorMessage=ex.Message.Length>1000?ex.Message[..1000]:ex.Message;
            job.LastError=ex.Message.Length>1000?ex.Message[..1000]:ex.Message;
            job.LeaseOwner=null;job.LeaseExpiresAtUtc=null;job.UpdatedAtUtc=DateTime.UtcNow;
            if(job.AttemptCount>=job.MaxAttempts){job.Status=BankAccountingJobStatus.DeadLettered;job.DeadLetteredAtUtc=DateTime.UtcNow;}
            else {job.Status=BankAccountingJobStatus.Queued;var delay=Math.Min(3600,30*Math.Pow(2,Math.Max(0,job.AttemptCount-1)));job.NextAttemptAtUtc=DateTime.UtcNow.AddSeconds(delay);}
            await db.SaveChangesAsync(ct);
        }
    }
}
