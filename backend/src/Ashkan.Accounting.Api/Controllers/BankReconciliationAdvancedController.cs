using System.Security.Claims;
using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Ashkan.Accounting.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/companies/{companyId:guid}/bank-reconciliation/advanced")]
public sealed class BankReconciliationAdvancedController(AccountingDbContext db) : ControllerBase
{
    private async Task<(bool Allowed, Guid UserId)> Access(Guid companyId, CancellationToken ct)
    {
        if (!CompanyAccess.TryGetUserId(User, out var userId)) return (false, Guid.Empty);
        return (await CompanyAccess.IsMemberAsync(db, userId, companyId, ct), userId);
    }

    [HttpGet("import-batches")]
    public async Task<IActionResult> ImportBatches(Guid companyId, Guid bankAccountId, CancellationToken ct)
    {
        var a = await Access(companyId, ct); if (!a.Allowed) return NotFound();
        if (!await db.BankAccounts.AnyAsync(x => x.Id == bankAccountId && x.CompanyId == companyId, ct)) return NotFound();
        return Ok(await db.BankStatementImportBatches.AsNoTracking().Where(x => x.CompanyId == companyId && x.BankAccountId == bankAccountId)
            .OrderByDescending(x => x.ImportedAtUtc).Take(100).Select(x => new { x.Id, x.FileName, x.FileType, x.TotalRows, x.ImportedRows, x.DuplicateRows, x.InvalidRows, x.Status, x.ErrorSummary, x.ImportedAtUtc }).ToListAsync(ct));
    }

    [HttpPost("allocations")]
    public async Task<IActionResult> Allocate(Guid companyId, CreateAllocationRequest request, CancellationToken ct)
    {
        var a = await Access(companyId, ct); if (!a.Allowed) return NotFound();
        if (request.Allocations is null || request.Allocations.Count is < 2 or > 20) return BadRequest(new { message = "Provide 2 to 20 allocation rows." });
        if (request.Allocations.Any(x => x.Amount <= 0) || request.Allocations.Select(x => x.StatementLineId).Distinct().Count() != request.Allocations.Count) return BadRequest(new { message = "Amounts must be positive and statement lines must be distinct." });
        var tx = await db.TreasuryTransactions.SingleOrDefaultAsync(x => x.Id == request.TreasuryTransactionId && x.CompanyId == companyId, ct);
        if (tx is null) return NotFound();
        if (tx.Type == TreasuryTransactionType.Payment && tx.PaymentStatus != PaymentLifecycleStatus.Executed && tx.PaymentStatus != PaymentLifecycleStatus.Settled) return Conflict(new { message = "Only executed payments can be allocated." });
        var ids = request.Allocations.Select(x => x.StatementLineId).ToArray();
        var lines = await db.BankStatementLines.Where(x => ids.Contains(x.Id) && x.CompanyId == companyId && x.BankAccountId == tx.BankAccountId).ToListAsync(ct);
        if (lines.Count != ids.Length || lines.Any(x => (x.Amount > 0) != (tx.Type == TreasuryTransactionType.Receipt) || x.CurrencyCode != tx.CurrencyCode)) return BadRequest(new { message = "All statement lines must match bank account, direction and currency." });
        if (request.Allocations.Any(a => a.Amount > Math.Abs(lines.Single(l => l.Id == a.StatementLineId).Amount))) return BadRequest(new { message = "An allocation cannot exceed its statement line amount." });
        var already = await db.BankStatementAllocations.Where(x => x.CompanyId == companyId && (x.TreasuryTransactionId == tx.Id || ids.Contains(x.BankStatementLineId))).ToListAsync(ct);
        if (already.Count > 0 || await db.BankStatementMatchLinks.AnyAsync(x => x.CompanyId == companyId && (x.TreasuryTransactionId == tx.Id || ids.Contains(x.BankStatementLineId)), ct)) return Conflict(new { message = "A selected item is already reconciled or allocated." });
        var total = request.Allocations.Sum(x => x.Amount);
        if (Math.Abs(total - tx.Amount) > request.AllowedDifference || request.AllowedDifference < 0 || request.AllowedDifference > 1000000) return BadRequest(new { message = "Allocation total is outside the permitted difference." });
        foreach (var item in request.Allocations) db.BankStatementAllocations.Add(new BankStatementAllocation { CompanyId = companyId, BankStatementLineId = item.StatementLineId, TreasuryTransactionId = tx.Id, AllocatedAmount = item.Amount, CurrencyCode = tx.CurrencyCode, CreatedByUserId = a.UserId });
        await db.SaveChangesAsync(ct);
        return Ok(new { tx.Id, allocationCount = request.Allocations.Count, allocatedAmount = total, transactionAmount = tx.Amount, remaining = tx.Amount - total });
    }

    [HttpPost("periods")]
    public async Task<IActionResult> CreatePeriod(Guid companyId, CreateReconciliationPeriodRequest request, CancellationToken ct)
    {
        var a = await Access(companyId, ct); if (!a.Allowed) return NotFound();
        if (request.PeriodEnd < request.PeriodStart || request.PeriodEnd.DayNumber - request.PeriodStart.DayNumber > 370) return BadRequest(new { message = "Period must be valid and no longer than 371 days." });
        var bank = await db.BankAccounts.SingleOrDefaultAsync(x => x.Id == request.BankAccountId && x.CompanyId == companyId, ct); if (bank is null) return NotFound();
        var exists = await db.BankReconciliationPeriods.AnyAsync(x => x.CompanyId == companyId && x.BankAccountId == bank.Id && x.PeriodStart == request.PeriodStart && x.PeriodEnd == request.PeriodEnd, ct); if (exists) return Conflict(new { message = "This reconciliation period already exists." });
        var movement = await db.BankStatementLines.Where(x => x.CompanyId == companyId && x.BankAccountId == bank.Id && x.TransactionDate >= request.PeriodStart && x.TransactionDate <= request.PeriodEnd).SumAsync(x => (decimal?)x.Amount, ct) ?? 0m;
        var calculated = request.OpeningBalance + movement; var difference = request.ClosingBalance - calculated;
        var period = new BankReconciliationPeriod { CompanyId = companyId, BankAccountId = bank.Id, PeriodStart = request.PeriodStart, PeriodEnd = request.PeriodEnd, OpeningBalance = request.OpeningBalance, ClosingBalance = request.ClosingBalance, StatementMovement = movement, CalculatedClosingBalance = calculated, Difference = difference, Status = difference == 0 ? "Balanced" : "Exception", Notes = request.Notes, CreatedByUserId = a.UserId };
        db.BankReconciliationPeriods.Add(period); await db.SaveChangesAsync(ct);
        return Ok(new { period.Id, period.PeriodStart, period.PeriodEnd, period.OpeningBalance, period.StatementMovement, period.CalculatedClosingBalance, period.ClosingBalance, period.Difference, period.Status, currency = bank.CurrencyCode });
    }

    [HttpGet("periods")]
    public async Task<IActionResult> Periods(Guid companyId, Guid bankAccountId, CancellationToken ct)
    {
        var a = await Access(companyId, ct); if (!a.Allowed) return NotFound();
        return Ok(await db.BankReconciliationPeriods.AsNoTracking().Where(x => x.CompanyId == companyId && x.BankAccountId == bankAccountId).OrderByDescending(x => x.PeriodEnd).Take(100).ToListAsync(ct));
    }

    [HttpGet("allocation-summary")]
    public async Task<IActionResult> AllocationSummary(Guid companyId, Guid bankAccountId, CancellationToken ct)
    {
        var a = await Access(companyId, ct); if (!a.Allowed) return NotFound();
        var q = db.BankStatementAllocations.AsNoTracking().Where(x => x.CompanyId == companyId && x.BankStatementLineId != Guid.Empty && db.BankStatementLines.Any(l => l.Id == x.BankStatementLineId && l.BankAccountId == bankAccountId));
        return Ok(new { allocations = await q.CountAsync(ct), allocatedAmount = await q.SumAsync(x => (decimal?)x.AllocatedAmount, ct) ?? 0m, currency = await db.BankAccounts.Where(x => x.Id == bankAccountId && x.CompanyId == companyId).Select(x => x.CurrencyCode).SingleOrDefaultAsync(ct) });
    }
}

public sealed record CreateAllocationRequest(Guid TreasuryTransactionId, List<AllocationItem> Allocations, decimal AllowedDifference = 0);
public sealed record AllocationItem(Guid StatementLineId, decimal Amount);
public sealed record CreateReconciliationPeriodRequest(Guid BankAccountId, DateOnly PeriodStart, DateOnly PeriodEnd, decimal OpeningBalance, decimal ClosingBalance, string? Notes);
