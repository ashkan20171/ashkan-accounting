using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Ashkan.Accounting.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/companies/{companyId:guid}/treasury")]
public sealed class TreasuryController(AccountingDbContext db) : ControllerBase
{
    [HttpGet("bank-accounts")]
    public async Task<IActionResult> BankAccounts(Guid companyId, CancellationToken ct)
    {
        if (!await CanAccess(companyId, ct)) return NotFound();
        var rows = await db.BankAccounts.AsNoTracking().Where(x => x.CompanyId == companyId)
            .OrderBy(x => x.BankName).Select(x => new BankAccountDto(x.Id, x.BankName, x.AccountTitle, x.AccountNumber, x.Iban, x.CurrencyCode, x.LedgerAccountId, x.IsActive)).ToListAsync(ct);
        return Ok(rows);
    }

    [HttpPost("bank-accounts")]
    public async Task<IActionResult> CreateBankAccount(Guid companyId, BankAccountRequest request, CancellationToken ct)
    {
        if (!await IsAdmin(companyId, ct)) return Forbid();
        var number = request.AccountNumber.Trim();
        if (await db.BankAccounts.AnyAsync(x => x.CompanyId == companyId && x.AccountNumber == number, ct)) return Conflict(new { message = "شماره حساب بانکی تکراری است." });
        if (request.BranchId is Guid branchId && !await db.Branches.AnyAsync(x => x.Id == branchId && x.CompanyId == companyId && x.IsActive, ct)) return BadRequest(new { message = "شعبه معتبر نیست." });
        if (request.LedgerAccountId is Guid ledgerId && !await db.Accounts.AnyAsync(x => x.Id == ledgerId && x.CompanyId == companyId && x.IsActive && x.AllowsPosting && x.Type == AccountType.Asset, ct)) return BadRequest(new { message = "حساب معین بانکی باید حساب فعال ثبت‌پذیر از نوع دارایی باشد." });
        var item = new BankAccount { CompanyId = companyId, BranchId = request.BranchId, BankName = request.BankName.Trim(), AccountTitle = request.AccountTitle.Trim(), AccountNumber = number, Iban = request.Iban?.Trim(), CurrencyCode = request.CurrencyCode.ToUpperInvariant(), LedgerAccountId = request.LedgerAccountId };
        db.BankAccounts.Add(item); await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(BankAccounts), new { companyId }, new BankAccountDto(item.Id, item.BankName, item.AccountTitle, item.AccountNumber, item.Iban, item.CurrencyCode, item.LedgerAccountId, item.IsActive));
    }

    [HttpGet("transactions")]
    public async Task<IActionResult> Transactions(Guid companyId, [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken ct)
    {
        if (!await CanAccess(companyId, ct)) return NotFound();
        var q = db.TreasuryTransactions.AsNoTracking().Where(x => x.CompanyId == companyId);
        if (from.HasValue) q = q.Where(x => x.TransactionDate >= from.Value);
        if (to.HasValue) q = q.Where(x => x.TransactionDate <= to.Value);
        var rows = await q.OrderByDescending(x => x.TransactionDate).Take(500)
            .Select(x => new TreasuryTransactionDto(x.Id, x.TransactionDate, x.Type, x.Channel, x.Amount, x.CurrencyCode, x.ReferenceNumber, x.Counterparty, x.Description, x.BankAccountId, x.JournalEntryId)).ToListAsync(ct);
        return Ok(rows);
    }

    [HttpPost("transactions")]
    public async Task<IActionResult> CreateTransaction(Guid companyId, TreasuryTransactionRequest request, CancellationToken ct)
    {
        if (!await CanAccess(companyId, ct)) return NotFound();
        if (request.Amount <= 0 || !Enum.IsDefined(request.Type) || !Enum.IsDefined(request.Channel) || request.Type == TreasuryTransactionType.Transfer) return BadRequest(new { message = "نوع عملیات یا مبلغ معتبر نیست. انتقال بین حساب‌ها در گردش‌کار اختصاصی مرحله بعد انجام می‌شود." });
        if (string.IsNullOrWhiteSpace(request.CurrencyCode) || request.CurrencyCode.Trim().Length != 3) return BadRequest(new { message = "کد ارز باید سه حرفی باشد." });
        var fiscal = await db.FiscalYears.SingleOrDefaultAsync(x => x.Id == request.FiscalYearId && x.CompanyId == companyId && x.IsActive && !x.IsClosed, ct);
        if (fiscal is null || request.TransactionDate < fiscal.StartDate || request.TransactionDate > fiscal.EndDate) return BadRequest(new { message = "تاریخ عملیات باید در سال مالی فعال شرکت باشد." });
        if (request.ProjectId.HasValue && !await db.Projects.AnyAsync(x=>x.Id==request.ProjectId && x.CompanyId==companyId && x.Status!=ProjectStatus.Cancelled,ct)) return BadRequest(new {message="پروژه معتبر نیست."});
        if (request.CostCenterId.HasValue && !await db.CostCenters.AnyAsync(x=>x.Id==request.CostCenterId && x.CompanyId==companyId && x.IsActive,ct)) return BadRequest(new {message="مرکز هزینه معتبر نیست."});
        BankAccount? bank = null;
        if (request.Channel == TreasuryChannel.Bank)
        {
            bank = await db.BankAccounts.SingleOrDefaultAsync(x => x.Id == request.BankAccountId && x.CompanyId == companyId && x.IsActive, ct);
            if (bank is null) return BadRequest(new { message = "حساب بانکی فعال و متعلق به شرکت انتخاب نشده است." });
            if (bank.CurrencyCode != request.CurrencyCode.ToUpperInvariant()) return BadRequest(new { message = "ارز عملیات با ارز حساب بانکی یکسان نیست." });
        }
        if (request.BranchId is Guid branchId && !await db.Branches.AnyAsync(x => x.Id == branchId && x.CompanyId == companyId && x.IsActive, ct)) return BadRequest(new { message = "شعبه معتبر نیست." });
        var cashLedgerId = bank?.LedgerAccountId;
        if (cashLedgerId is null) return BadRequest(new { message = "برای ایجاد سند حسابداری، حساب کل/معین بانکی یا صندوق باید به عملیات متصل شود." });
        var counter = await db.Accounts.SingleOrDefaultAsync(x => x.Id == request.CounterAccountId && x.CompanyId == companyId && x.IsActive && x.AllowsPosting, ct);
        if (counter is null || counter.Id == cashLedgerId) return BadRequest(new { message = "حساب مقابل معتبر نیست." });
        var cash = await db.Accounts.SingleAsync(x => x.Id == cashLedgerId, ct);
        var journal = new JournalEntry { CompanyId = companyId, FiscalYearId = fiscal.Id, Number = $"TR-{Guid.NewGuid():N}"[..15].ToUpperInvariant(), EntryDate = request.TransactionDate, Description = request.Description?.Trim(), Status = JournalEntryStatus.Draft };
        var isReceipt = request.Type == TreasuryTransactionType.Receipt;
        journal.Lines.Add(new JournalEntryLine { AccountId = isReceipt ? cash.Id : counter.Id, Debit = isReceipt ? request.Amount : 0, Credit = isReceipt ? 0 : request.Amount, Description = request.Description, ProjectId=request.ProjectId, CostCenterId=request.CostCenterId });
        journal.Lines.Add(new JournalEntryLine { AccountId = isReceipt ? counter.Id : cash.Id, Debit = isReceipt ? 0 : request.Amount, Credit = isReceipt ? request.Amount : 0, Description = request.Description, ProjectId=request.ProjectId, CostCenterId=request.CostCenterId });
        var tx = new TreasuryTransaction { CompanyId = companyId, FiscalYearId = fiscal.Id, BranchId = request.BranchId, BankAccountId = bank?.Id, JournalEntry = journal, Type = request.Type, PaymentStatus = request.Type == TreasuryTransactionType.Payment ? PaymentLifecycleStatus.Draft : PaymentLifecycleStatus.Settled, Channel = request.Channel, TransactionDate = request.TransactionDate, Amount = request.Amount, CurrencyCode = request.CurrencyCode.ToUpperInvariant(), ReferenceNumber = request.ReferenceNumber.Trim(), Counterparty = request.Counterparty?.Trim(), Description = request.Description?.Trim(), ProjectId=request.ProjectId, CostCenterId=request.CostCenterId };
        await using var dbTx = await db.Database.BeginTransactionAsync(ct);
        db.JournalEntries.Add(journal); db.TreasuryTransactions.Add(tx);
        await db.SaveChangesAsync(ct); await dbTx.CommitAsync(ct);
        return CreatedAtAction(nameof(Transactions), new { companyId }, new TreasuryTransactionDto(tx.Id, tx.TransactionDate, tx.Type, tx.Channel, tx.Amount, tx.CurrencyCode, tx.ReferenceNumber, tx.Counterparty, tx.Description, tx.BankAccountId, tx.JournalEntryId));
    }

    [HttpGet("payments")]
    public async Task<IActionResult> Payments(Guid companyId, [FromQuery] PaymentLifecycleStatus? status, CancellationToken ct)
    {
        if (!await CanAccess(companyId, ct)) return NotFound();
        var query = db.TreasuryTransactions.AsNoTracking().Where(x => x.CompanyId == companyId && x.Type == TreasuryTransactionType.Payment);
        if (status.HasValue) query = query.Where(x => x.PaymentStatus == status.Value);
        return Ok(await query.OrderByDescending(x => x.TransactionDate).Take(500)
            .Select(x => new { x.Id, x.TransactionDate, x.Amount, x.CurrencyCode, x.ReferenceNumber, x.Counterparty,
                x.PaymentStatus, x.ApprovedAtUtc, x.ExecutedAtUtc, x.SettledAtUtc, x.BankExecutionReference, x.BankAccountId }).ToListAsync(ct));
    }

    [HttpPost("payments/{paymentId:guid}/execute")]
    public async Task<IActionResult> ExecutePayment(Guid companyId, Guid paymentId, ExecutePaymentRequest request, CancellationToken ct)
    {
        if (!await IsAdmin(companyId, ct)) return Forbid();
        var payment = await db.TreasuryTransactions.SingleOrDefaultAsync(x => x.Id == paymentId && x.CompanyId == companyId && x.Type == TreasuryTransactionType.Payment, ct);
        if (payment is null) return NotFound();
        if (payment.PaymentStatus != PaymentLifecycleStatus.Approved) return Conflict(new { message = "Only approved payments can be executed." });
        var reference = request.BankExecutionReference.Trim();
        if (string.IsNullOrWhiteSpace(reference) || reference.Length > 100) return BadRequest(new { message = "A valid bank execution reference is required." });
        if (await db.TreasuryTransactions.AnyAsync(x => x.CompanyId == companyId && x.Id != paymentId && x.BankExecutionReference == reference, ct))
            return Conflict(new { message = "Bank execution reference already exists in this company." });
        payment.BankExecutionReference = reference; payment.ExecutedAtUtc = DateTime.UtcNow; payment.PaymentStatus = PaymentLifecycleStatus.Executed;
        await db.SaveChangesAsync(ct);
        return Ok(new { payment.Id, payment.PaymentStatus, payment.ExecutedAtUtc, payment.BankExecutionReference });
    }

    [HttpPost("payments/{paymentId:guid}/cancel")]
    public async Task<IActionResult> CancelPayment(Guid companyId, Guid paymentId, CancellationToken ct)
    {
        if (!await IsAdmin(companyId, ct)) return Forbid();
        var payment = await db.TreasuryTransactions.SingleOrDefaultAsync(x => x.Id == paymentId && x.CompanyId == companyId && x.Type == TreasuryTransactionType.Payment, ct);
        if (payment is null) return NotFound();
        if (payment.PaymentStatus is PaymentLifecycleStatus.Executed or PaymentLifecycleStatus.Settled or PaymentLifecycleStatus.Cancelled)
            return Conflict(new { message = "Executed, settled or cancelled payments cannot be cancelled." });
        payment.PaymentStatus = PaymentLifecycleStatus.Cancelled;
        await db.SaveChangesAsync(ct); return NoContent();
    }

    [HttpGet("cheques")]
    public async Task<IActionResult> Cheques(Guid companyId, [FromQuery] ChequeStatus? status, CancellationToken ct)
    {
        if (!await CanAccess(companyId, ct)) return NotFound();
        var q = db.Cheques.AsNoTracking().Where(x => x.CompanyId == companyId);
        if (status.HasValue) q = q.Where(x => x.Status == status.Value);
        var rows = await q.OrderBy(x => x.DueDate).Select(x => new ChequeDto(x.Id, x.Direction, x.Status, x.Number, x.BankName, x.PartyName, x.Amount, x.CurrencyCode, x.IssueDate, x.DueDate)).ToListAsync(ct);
        return Ok(rows);
    }

    [HttpPost("cheques")]
    public async Task<IActionResult> CreateCheque(Guid companyId, ChequeRequest request, CancellationToken ct)
    {
        if (!await CanAccess(companyId, ct)) return NotFound();
        if (request.Amount <= 0 || request.DueDate < request.IssueDate || !Enum.IsDefined(request.Direction)) return BadRequest(new { message = "مبلغ، جهت یا تاریخ چک معتبر نیست." });
        if (request.BankAccountId is Guid bankId && !await db.BankAccounts.AnyAsync(x => x.Id == bankId && x.CompanyId == companyId && x.IsActive, ct)) return BadRequest(new { message = "حساب بانکی معتبر نیست." });
        var cheque = new Cheque { CompanyId = companyId, BankAccountId = request.BankAccountId, Direction = request.Direction, Number = request.Number.Trim(), BankName = request.BankName.Trim(), PartyName = request.PartyName.Trim(), Amount = request.Amount, CurrencyCode = request.CurrencyCode.ToUpperInvariant(), IssueDate = request.IssueDate, DueDate = request.DueDate, Description = request.Description?.Trim(), ProjectId=request.ProjectId, CostCenterId=request.CostCenterId };
        db.Cheques.Add(cheque);
        try { await db.SaveChangesAsync(ct); } catch (DbUpdateException) { return Conflict(new { message = "شماره چک با همین جهت قبلاً ثبت شده است." }); }
        return CreatedAtAction(nameof(Cheques), new { companyId }, new ChequeDto(cheque.Id, cheque.Direction, cheque.Status, cheque.Number, cheque.BankName, cheque.PartyName, cheque.Amount, cheque.CurrencyCode, cheque.IssueDate, cheque.DueDate));
    }

    [HttpPatch("cheques/{chequeId:guid}/status")]
    public async Task<IActionResult> UpdateChequeStatus(Guid companyId, Guid chequeId, ChequeStatusRequest request, CancellationToken ct)
    {
        if (!await IsAdmin(companyId, ct)) return Forbid();
        if (!Enum.IsDefined(request.Status)) return BadRequest();
        var cheque = await db.Cheques.SingleOrDefaultAsync(x => x.Id == chequeId && x.CompanyId == companyId, ct);
        if (cheque is null) return NotFound();
        var allowed = (cheque.Status, request.Status) switch
        {
            (ChequeStatus.Registered, ChequeStatus.Deposited or ChequeStatus.Cancelled or ChequeStatus.Returned) => true,
            (ChequeStatus.Deposited, ChequeStatus.Cleared or ChequeStatus.Bounced or ChequeStatus.Returned) => true,
            (ChequeStatus.Bounced, ChequeStatus.Deposited or ChequeStatus.Cancelled) => true,
            _ => false
        };
        if (!allowed) return Conflict(new { message = "تغییر وضعیت انتخاب‌شده با چرخه وضعیت چک سازگار نیست." });
        cheque.Status = request.Status; await db.SaveChangesAsync(ct);
        return Ok(new ChequeDto(cheque.Id, cheque.Direction, cheque.Status, cheque.Number, cheque.BankName, cheque.PartyName, cheque.Amount, cheque.CurrencyCode, cheque.IssueDate, cheque.DueDate));
    }

    private async Task<bool> CanAccess(Guid companyId, CancellationToken ct) => CompanyAccess.TryGetUserId(User, out var uid) && await CompanyAccess.IsMemberAsync(db, uid, companyId, ct);
    private async Task<bool> IsAdmin(Guid companyId, CancellationToken ct) => CompanyAccess.TryGetUserId(User, out var uid) && await CompanyAccess.IsCompanyAdminAsync(db, uid, companyId, ct);
}

public sealed record BankAccountRequest([Required, StringLength(120)] string BankName, [Required, StringLength(160)] string AccountTitle, [Required, StringLength(40)] string AccountNumber, [StringLength(40)] string? Iban, [StringLength(3, MinimumLength = 3)] string CurrencyCode, Guid? BranchId, Guid? LedgerAccountId);
public sealed record BankAccountDto(Guid Id, string BankName, string AccountTitle, string AccountNumber, string? Iban, string CurrencyCode, Guid? LedgerAccountId, bool IsActive);
public sealed record TreasuryTransactionRequest(Guid FiscalYearId, Guid? BranchId, Guid? BankAccountId, Guid CounterAccountId, TreasuryTransactionType Type, TreasuryChannel Channel, DateOnly TransactionDate, decimal Amount, string CurrencyCode, [Required, StringLength(60)] string ReferenceNumber, string? Counterparty, string? Description, Guid? ProjectId=null, Guid? CostCenterId=null);
public sealed record TreasuryTransactionDto(Guid Id, DateOnly TransactionDate, TreasuryTransactionType Type, TreasuryChannel Channel, decimal Amount, string CurrencyCode, string ReferenceNumber, string? Counterparty, string? Description, Guid? BankAccountId, Guid? JournalEntryId);
public sealed record ChequeRequest(Guid? BankAccountId, ChequeDirection Direction, [Required, StringLength(60)] string Number, [Required, StringLength(120)] string BankName, [Required, StringLength(180)] string PartyName, decimal Amount, string CurrencyCode, DateOnly IssueDate, DateOnly DueDate, string? Description);
public sealed record ChequeStatusRequest(ChequeStatus Status);
public sealed record ChequeDto(Guid Id, ChequeDirection Direction, ChequeStatus Status, string Number, string BankName, string PartyName, decimal Amount, string CurrencyCode, DateOnly IssueDate, DateOnly DueDate);

public sealed record ExecutePaymentRequest([Required, StringLength(100)] string BankExecutionReference);
