using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Ashkan.Accounting.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ClosedXML.Excel;
using System.Globalization;
using System.Text;

namespace Ashkan.Accounting.Api.Controllers;

[ApiController, Authorize, Route("api/companies/{companyId:guid}/bank-reconciliation")]
public sealed class BankReconciliationController(AccountingDbContext db) : ControllerBase
{
    private async Task<(bool Allowed, Guid UserId)> Access(Guid companyId, CancellationToken ct)
    {
        if (!CompanyAccess.TryGetUserId(User, out var userId)) return (false, Guid.Empty);
        return (await CompanyAccess.IsMemberAsync(db, userId, companyId, ct), userId);
    }

    [HttpPost("statement-lines/import")]
    public async Task<IActionResult> Import(Guid companyId, ImportStatementRequest request, CancellationToken ct)
    {
        var access = await Access(companyId, ct); if (!access.Allowed) return NotFound();
        if (request.Lines is null || request.Lines.Count is < 1 or > 2000) return BadRequest(new { message = "Import between 1 and 2,000 statement lines." });
        var bank = await db.BankAccounts.SingleOrDefaultAsync(x => x.Id == request.BankAccountId && x.CompanyId == companyId && x.IsActive, ct);
        if (bank is null) return BadRequest(new { message = "Active company bank account was not found." });
        var inserted = 0; var duplicates = 0;
        foreach (var row in request.Lines)
        {
            if (row.Amount == 0 || row.CurrencyCode?.Trim().ToUpperInvariant() != bank.CurrencyCode ||
                string.IsNullOrWhiteSpace(row.ExternalReference) || row.ExternalReference.Length > 100)
                return BadRequest(new { message = "Each line needs a non-zero amount, matching currency and external reference." });
            var reference = row.ExternalReference.Trim();
            if (await db.BankStatementLines.AnyAsync(x => x.CompanyId == companyId && x.BankAccountId == bank.Id && x.ExternalReference == reference, ct))
            { duplicates++; continue; }
            db.BankStatementLines.Add(new BankStatementLine { CompanyId = companyId, BankAccountId = bank.Id,
                TransactionDate = row.TransactionDate, ExternalReference = reference, Description = row.Description?.Trim() ?? "",
                Amount = row.Amount, CurrencyCode = bank.CurrencyCode });
            inserted++;
        }
        await db.SaveChangesAsync(ct);
        return Ok(new { inserted, duplicates, total = request.Lines.Count });
    }

    [HttpPost("statement-lines/import-file")]
    [RequestSizeLimit(10_000_000)]
    public async Task<IActionResult> ImportFile(Guid companyId, [FromForm] Guid bankAccountId, [FromForm] IFormFile file, CancellationToken ct)
    {
        var access = await Access(companyId, ct); if (!access.Allowed) return NotFound();
        if (file is null || file.Length == 0 || file.Length > 10_000_000) return BadRequest(new { message = "Choose a non-empty CSV/XLSX file up to 10 MB." });
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (ext is not (".csv" or ".xlsx")) return BadRequest(new { message = "Only CSV and XLSX files are supported." });
        var bank = await db.BankAccounts.SingleOrDefaultAsync(x => x.Id == bankAccountId && x.CompanyId == companyId && x.IsActive, ct);
        if (bank is null) return BadRequest(new { message = "Active company bank account was not found." });
        var parsed = new List<StatementLineInput>();
        try
        {
            await using var stream = file.OpenReadStream();
            if (ext == ".csv")
            {
                using var reader = new StreamReader(stream, Encoding.UTF8, true);
                var header = await reader.ReadLineAsync(ct);
                if (header is null) return BadRequest(new { message = "CSV file is empty." });
                var columns = header.Split(',').Select((v,i)=>(Name:v.Trim().Trim('"').ToLowerInvariant(),Index:i))
                    .ToDictionary(x=>x.Name,x=>x.Index);
                string[] required = ["date","reference","amount"];
                if (required.Any(x=>!columns.ContainsKey(x))) return BadRequest(new { message = "CSV headers must include date,reference,amount; description and currency are optional." });
                string? line;
                var rowNo=1;
                while ((line=await reader.ReadLineAsync(ct)) is not null)
                {
                    rowNo++; if (string.IsNullOrWhiteSpace(line)) continue;
                    var cells = SplitCsv(line);
                    string Get(string key,string fallback="") => columns.TryGetValue(key,out var ix)&&ix<cells.Count?cells[ix]:fallback;
                    if (!DateOnly.TryParse(Get("date"),CultureInfo.InvariantCulture,DateTimeStyles.None,out var date) ||
                        !decimal.TryParse(Get("amount"),NumberStyles.Number,CultureInfo.InvariantCulture,out var amount))
                        return BadRequest(new { message = $"Invalid date or amount on CSV row {rowNo}." });
                    parsed.Add(new StatementLineInput(date,Get("reference"),Get("description"),amount,Get("currency",bank.CurrencyCode)));
                    if(parsed.Count>2000) return BadRequest(new { message = "Maximum 2,000 rows per import." });
                }
            }
            else
            {
                using var workbook = new XLWorkbook(stream);
                var sheet = workbook.Worksheets.FirstOrDefault();
                if (sheet is null) return BadRequest(new { message = "Workbook has no worksheet." });
                var used=sheet.RangeUsed(); if(used is null) return BadRequest(new { message = "Worksheet is empty." });
                var headerRow=used.FirstRowUsed(); var headers=headerRow.Cells().ToDictionary(c=>c.GetString().Trim().ToLowerInvariant(),c=>c.Address.ColumnNumber);
                if(!headers.ContainsKey("date")||!headers.ContainsKey("reference")||!headers.ContainsKey("amount"))
                    return BadRequest(new { message = "XLSX headers must include date, reference and amount; description and currency are optional." });
                foreach(var row in used.RowsUsed().Skip(1))
                {
                    var dateCell=row.Cell(headers["date"]); DateOnly date;
                    if(dateCell.DataType==XLDataType.DateTime) date=DateOnly.FromDateTime(dateCell.GetDateTime());
                    else if(!DateOnly.TryParse(dateCell.GetString(),CultureInfo.InvariantCulture,DateTimeStyles.None,out date))
                        return BadRequest(new { message = $"Invalid date on worksheet row {row.RowNumber()}." });
                    var amountCell=row.Cell(headers["amount"]); decimal amount;
                    if(amountCell.TryGetValue<decimal>(out var numeric)) amount=numeric;
                    else if(!decimal.TryParse(amountCell.GetString(),NumberStyles.Number,CultureInfo.InvariantCulture,out amount))
                        return BadRequest(new { message = $"Invalid amount on worksheet row {row.RowNumber()}." });
                    string Get(string key,string fallback="")=>headers.TryGetValue(key,out var col)?row.Cell(col).GetString():fallback;
                    parsed.Add(new StatementLineInput(date,Get("reference"),Get("description"),amount,Get("currency",bank.CurrencyCode)));
                    if(parsed.Count>2000) return BadRequest(new { message = "Maximum 2,000 rows per import." });
                }
            }
        }
        catch(Exception ex) when(ex is not OperationCanceledException)
        { return BadRequest(new { message = "Unable to parse the uploaded file.", detail = ex.Message }); }
        if(parsed.Count==0) return BadRequest(new { message = "No data rows were found." });
        var inserted=0; var duplicates=0;
        foreach(var row in parsed)
        {
            if(row.Amount==0||row.CurrencyCode.Trim().ToUpperInvariant()!=bank.CurrencyCode||string.IsNullOrWhiteSpace(row.ExternalReference))
                return BadRequest(new { message = "Rows must have non-zero amount, matching currency and reference." });
            var reference=row.ExternalReference.Trim();
            if(await db.BankStatementLines.AnyAsync(x=>x.CompanyId==companyId&&x.BankAccountId==bank.Id&&x.ExternalReference==reference,ct)){duplicates++;continue;}
            db.BankStatementLines.Add(new BankStatementLine{CompanyId=companyId,BankAccountId=bank.Id,TransactionDate=row.TransactionDate,
                ExternalReference=reference,Description=row.Description?.Trim()??"",Amount=row.Amount,CurrencyCode=bank.CurrencyCode});
            inserted++;
        }
        var batch = new BankStatementImportBatch { CompanyId = companyId, BankAccountId = bank.Id, FileName = Path.GetFileName(file.FileName), FileType = ext, TotalRows = parsed.Count, ImportedRows = inserted, DuplicateRows = duplicates, InvalidRows = 0, Status = "Completed", ImportedByUserId = access.UserId };
        db.BankStatementImportBatches.Add(batch);
        await db.SaveChangesAsync(ct);
        return Ok(new { batchId = batch.Id, inserted, duplicates, invalid = 0, total = parsed.Count });
    }

    private static List<string> SplitCsv(string line)
    {
        var result=new List<string>(); var current=new StringBuilder(); var quoted=false;
        for(var i=0;i<line.Length;i++){var ch=line[i];if(ch=='"'){if(quoted&&i+1<line.Length&&line[i+1]=='"'){current.Append('"');i++;}else quoted=!quoted;}
            else if(ch==','&&!quoted){result.Add(current.ToString());current.Clear();}else current.Append(ch);}
        result.Add(current.ToString());return result;
    }

    [HttpGet("suggestions")]
    public async Task<IActionResult> Suggestions(Guid companyId, Guid bankAccountId, [FromQuery] decimal amountTolerance = 0, [FromQuery] int dateWindowDays = 0, CancellationToken ct = default)
    {
        var access=await Access(companyId,ct);if(!access.Allowed)return NotFound();
        if(amountTolerance<0||amountTolerance>1000000||dateWindowDays<0||dateWindowDays>10)return BadRequest(new{message="Tolerance must be 0..1,000,000 and date window 0..10 days."});
        var bank=await db.BankAccounts.SingleOrDefaultAsync(x=>x.Id==bankAccountId&&x.CompanyId==companyId,ct);if(bank is null)return NotFound();
        var lines=await db.BankStatementLines.Where(x=>x.CompanyId==companyId&&x.BankAccountId==bank.Id&&x.MatchedTreasuryTransactionId==null).OrderBy(x=>x.TransactionDate).Take(500).ToListAsync(ct);
        var output=new List<object>();
        foreach(var line in lines)
        {
            var type=line.Amount>0?TreasuryTransactionType.Receipt:TreasuryTransactionType.Payment;var amount=Math.Abs(line.Amount);
            var candidates=await db.TreasuryTransactions.AsNoTracking().Where(x=>x.CompanyId==companyId&&x.BankAccountId==bank.Id&&x.Type==type&&x.CurrencyCode==line.CurrencyCode&&
                x.PaymentStatus!=PaymentLifecycleStatus.Cancelled&&Math.Abs(x.Amount-amount)<=amountTolerance&&
                x.TransactionDate>=line.TransactionDate.AddDays(-dateWindowDays)&&x.TransactionDate<=line.TransactionDate.AddDays(dateWindowDays))
                .OrderBy(x=>Math.Abs(x.Amount-amount)).ThenBy(x=>Math.Abs(x.TransactionDate.DayNumber-line.TransactionDate.DayNumber)).Take(5)
                .Select(x=>new{x.Id,x.Amount,x.TransactionDate,x.ReferenceNumber,x.PaymentStatus}).ToListAsync(ct);
            var ranked=candidates.Select(x=>new {x.Id,x.Amount,x.TransactionDate,x.ReferenceNumber,x.PaymentStatus,
                score=Math.Max(0,100-(double)(Math.Abs(x.Amount-amount)/(amount==0?1:amount)*50)-(Math.Abs(x.TransactionDate.DayNumber-line.TransactionDate.DayNumber)*5))}).ToList();
            var groupCandidates=await db.TreasuryTransactions.AsNoTracking().Where(x=>x.CompanyId==companyId&&x.BankAccountId==bank.Id&&x.Type==type&&x.CurrencyCode==line.CurrencyCode&&
                x.PaymentStatus!=PaymentLifecycleStatus.Cancelled&&x.TransactionDate>=line.TransactionDate.AddDays(-dateWindowDays)&&x.TransactionDate<=line.TransactionDate.AddDays(dateWindowDays))
                .OrderBy(x=>x.TransactionDate).Take(100).Select(x=>new{x.Id,x.Amount,x.TransactionDate,x.ReferenceNumber,x.PaymentStatus}).ToListAsync(ct);
            var pairs=groupCandidates.Where(x=>Math.Abs(x.Amount-amount)<=amountTolerance).Take(5).Select(x=>new[]{x.Id});
            var pairGroups=groupCandidates.Where(x=>x.Amount<amount).SelectMany(a=>groupCandidates.Where(b=>b.Id!=a.Id&&Math.Abs((a.Amount+b.Amount)-amount)<=amountTolerance).Select(b=>new[]{a.Id,b.Id})).Take(5);
            output.Add(new{statementLineId=line.Id,line.ExternalReference,line.Amount,line.TransactionDate,candidates=ranked,
                groupedCandidates=pairGroups.Select(g=>new{transactionIds=g,confidence=85}).Concat(pairs.Select(g=>new{transactionIds=g,confidence=70})).Take(5)});
        }
        return Ok(output);
    }

    [HttpGet("statement-lines")]
    public async Task<IActionResult> Lines(Guid companyId, Guid bankAccountId, [FromQuery] bool unmatchedOnly = false, CancellationToken ct = default)
    {
        var access = await Access(companyId, ct); if (!access.Allowed) return NotFound();
        var query = db.BankStatementLines.AsNoTracking().Where(x => x.CompanyId == companyId && x.BankAccountId == bankAccountId);
        if (unmatchedOnly) query = query.Where(x => x.MatchedTreasuryTransactionId == null);
        return Ok(await query.OrderByDescending(x => x.TransactionDate).Take(2000)
            .Select(x => new { x.Id, x.TransactionDate, x.ExternalReference, x.Description, x.Amount, x.CurrencyCode, x.MatchedTreasuryTransactionId, x.MatchedAtUtc }).ToListAsync(ct));
    }

    [HttpPost("auto-match")]
    public async Task<IActionResult> AutoMatch(Guid companyId, AutoMatchRequest request, CancellationToken ct)
    {
        var access = await Access(companyId, ct); if (!access.Allowed) return NotFound();
        var bank = await db.BankAccounts.SingleOrDefaultAsync(x => x.Id == request.BankAccountId && x.CompanyId == companyId, ct);
        if (bank is null) return NotFound();
        var lines = await db.BankStatementLines.Where(x => x.CompanyId == companyId && x.BankAccountId == bank.Id && x.MatchedTreasuryTransactionId == null).ToListAsync(ct);
        var matched = 0;
        foreach (var line in lines)
        {
            var expectedType = line.Amount > 0 ? TreasuryTransactionType.Receipt : TreasuryTransactionType.Payment;
            var amount = Math.Abs(line.Amount);
            var candidates = await db.TreasuryTransactions.Where(x => x.CompanyId == companyId && x.BankAccountId == bank.Id &&
                x.Type == expectedType && x.Amount == amount && x.CurrencyCode == line.CurrencyCode &&
                x.TransactionDate == line.TransactionDate && x.PaymentStatus != PaymentLifecycleStatus.Cancelled &&
                !db.BankStatementLines.Any(b => b.MatchedTreasuryTransactionId == x.Id) &&
                !db.BankStatementMatchLinks.Any(link => link.TreasuryTransactionId == x.Id))
                .OrderBy(x => x.CreatedAtUtc).Take(2).ToListAsync(ct);
            if (candidates.Count != 1) continue;
            var tx = candidates[0];
            if (tx.Type == TreasuryTransactionType.Payment && tx.PaymentStatus != PaymentLifecycleStatus.Executed) continue;
            line.MatchedTreasuryTransactionId = tx.Id; line.MatchedAtUtc = DateTime.UtcNow; line.MatchedByUserId = access.UserId;
            db.BankStatementMatchLinks.Add(new BankStatementMatchLink { CompanyId = companyId, BankStatementLineId = line.Id, TreasuryTransactionId = tx.Id });
            if (tx.Type == TreasuryTransactionType.Payment) { tx.PaymentStatus = PaymentLifecycleStatus.Settled; tx.SettledAtUtc = DateTime.UtcNow; }
            matched++;
        }
        await db.SaveChangesAsync(ct);
        return Ok(new { matched, remaining = lines.Count - matched, rule = "unique exact date, amount, currency and bank account; signed statement amount determines receipt/payment" });
    }

    [HttpPost("statement-lines/{lineId:guid}/match")]
    public async Task<IActionResult> ManualMatch(Guid companyId, Guid lineId, ManualMatchRequest request, CancellationToken ct)
    {
        var access = await Access(companyId, ct); if (!access.Allowed) return NotFound();
        var line = await db.BankStatementLines.SingleOrDefaultAsync(x => x.Id == lineId && x.CompanyId == companyId, ct);
        if (line is null) return NotFound();
        if (line.MatchedTreasuryTransactionId.HasValue) return Conflict(new { message = "Statement line is already matched." });
        var tx = await db.TreasuryTransactions.SingleOrDefaultAsync(x => x.Id == request.TreasuryTransactionId &&
            x.CompanyId == companyId && x.BankAccountId == line.BankAccountId, ct);
        if (tx is null) return NotFound();
        var expectedType = line.Amount > 0 ? TreasuryTransactionType.Receipt : TreasuryTransactionType.Payment;
        if (tx.Type != expectedType || tx.Amount != Math.Abs(line.Amount) || tx.CurrencyCode != line.CurrencyCode)
            return BadRequest(new { message = "Direction, amount or currency does not match the bank statement line." });
        if (tx.Type == TreasuryTransactionType.Payment && tx.PaymentStatus != PaymentLifecycleStatus.Executed)
            return Conflict(new { message = "Only executed payments can be reconciled." });
        if (await db.BankStatementLines.AnyAsync(x => x.MatchedTreasuryTransactionId == tx.Id, ct) ||
            await db.BankStatementMatchLinks.AnyAsync(x => x.TreasuryTransactionId == tx.Id, ct))
            return Conflict(new { message = "Treasury transaction is already reconciled." });
        line.MatchedTreasuryTransactionId = tx.Id; line.MatchedAtUtc = DateTime.UtcNow; line.MatchedByUserId = access.UserId;
        db.BankStatementMatchLinks.Add(new BankStatementMatchLink { CompanyId = companyId, BankStatementLineId = line.Id, TreasuryTransactionId = tx.Id });
        if (tx.Type == TreasuryTransactionType.Payment) { tx.PaymentStatus = PaymentLifecycleStatus.Settled; tx.SettledAtUtc = DateTime.UtcNow; }
        await db.SaveChangesAsync(ct); return Ok(new { line.Id, tx.Id, line.MatchedAtUtc });
    }

    [HttpPost("statement-lines/{lineId:guid}/match-group")]
    public async Task<IActionResult> MatchGroup(Guid companyId,Guid lineId,GroupMatchRequest request,CancellationToken ct)
    {
        var access=await Access(companyId,ct);if(!access.Allowed)return NotFound();
        if(request.TreasuryTransactionIds is null||request.TreasuryTransactionIds.Count is <1 or >10||request.TreasuryTransactionIds.Distinct().Count()!=request.TreasuryTransactionIds.Count)
            return BadRequest(new{message="Select 1 to 10 distinct transactions."});
        var line=await db.BankStatementLines.SingleOrDefaultAsync(x=>x.Id==lineId&&x.CompanyId==companyId,ct);
        if(line is null)return NotFound();if(line.MatchedTreasuryTransactionId.HasValue)return Conflict(new{message="Statement line is already matched."});
        var type=line.Amount>0?TreasuryTransactionType.Receipt:TreasuryTransactionType.Payment;
        var txs=await db.TreasuryTransactions.Where(x=>request.TreasuryTransactionIds.Contains(x.Id)&&x.CompanyId==companyId&&x.BankAccountId==line.BankAccountId&&x.Type==type&&x.CurrencyCode==line.CurrencyCode).ToListAsync(ct);
        if(txs.Count!=request.TreasuryTransactionIds.Count||txs.Any(x=>x.Type==TreasuryTransactionType.Payment&&x.PaymentStatus!=PaymentLifecycleStatus.Executed))
            return BadRequest(new{message="All selected transactions must belong to this bank account and be eligible for reconciliation."});
        if(await db.BankStatementLines.AnyAsync(x=>x.MatchedTreasuryTransactionId!=null&&request.TreasuryTransactionIds.Contains(x.MatchedTreasuryTransactionId.Value),ct) ||
            await db.BankStatementMatchLinks.AnyAsync(x=>request.TreasuryTransactionIds.Contains(x.TreasuryTransactionId),ct))
            return Conflict(new{message="At least one transaction is already reconciled."});
        var sum=txs.Sum(x=>x.Amount);if(Math.Abs(sum-Math.Abs(line.Amount))>request.AmountTolerance||request.AmountTolerance<0)
            return BadRequest(new{message="Selected transaction total is outside the permitted amount tolerance."});
        line.MatchedTreasuryTransactionId=txs[0].Id;line.MatchedAtUtc=DateTime.UtcNow;line.MatchedByUserId=access.UserId;
        foreach(var tx in txs) db.BankStatementMatchLinks.Add(new BankStatementMatchLink{CompanyId=companyId,BankStatementLineId=line.Id,TreasuryTransactionId=tx.Id});
        db.WorkflowAuditEvents.Add(new WorkflowAuditEvent{CompanyId=companyId,ApprovalId=Guid.Empty,ActorUserId=access.UserId,EventType="BankGroupMatch",
            Details=$"Statement line {line.Id}; transaction IDs: {string.Join(",",txs.Select(x=>x.Id))}; sum={sum}."});
        foreach(var tx in txs.Where(x=>x.Type==TreasuryTransactionType.Payment)){tx.PaymentStatus=PaymentLifecycleStatus.Settled;tx.SettledAtUtc=DateTime.UtcNow;}
        await db.SaveChangesAsync(ct);return Ok(new{line.Id,matchedTransactionCount=txs.Count,matchedAmount=sum});
    }

    [HttpGet("summary")]
    public async Task<IActionResult> Summary(Guid companyId, Guid bankAccountId, CancellationToken ct)
    {
        var access = await Access(companyId, ct); if (!access.Allowed) return NotFound();
        var lines = db.BankStatementLines.AsNoTracking().Where(x => x.CompanyId == companyId && x.BankAccountId == bankAccountId);
        var total = await lines.CountAsync(ct); var matched = await lines.CountAsync(x => x.MatchedTreasuryTransactionId != null, ct);
        var statementNet = await lines.SumAsync(x => (decimal?)x.Amount, ct) ?? 0m;
        return Ok(new { totalLines = total, matchedLines = matched, unmatchedLines = total - matched, statementNet, currency = await db.BankAccounts.Where(x => x.Id == bankAccountId && x.CompanyId == companyId).Select(x => x.CurrencyCode).SingleOrDefaultAsync(ct) });
    }
}

public sealed record ImportStatementRequest(Guid BankAccountId, List<StatementLineInput> Lines);
public sealed record StatementLineInput(DateOnly TransactionDate, [Required, StringLength(100)] string ExternalReference, [StringLength(500)] string? Description, decimal Amount, string CurrencyCode);
public sealed record AutoMatchRequest(Guid BankAccountId);
public sealed record ManualMatchRequest(Guid TreasuryTransactionId);

public sealed record GroupMatchRequest(List<Guid> TreasuryTransactionIds, decimal AmountTolerance = 0);
