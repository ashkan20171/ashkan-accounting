using Ashkan.Accounting.Api.Data;
using Ashkan.Accounting.Api.Domain.Entities;
using Ashkan.Accounting.Api.Identity;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Security;

public sealed class SecurityDetectionWorker(IServiceScopeFactory scopeFactory, ILogger<SecurityDetectionWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(2);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await EvaluateAllCompanies(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogError(ex, "Security detection cycle failed."); }
            try { await timer.WaitForNextTickAsync(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
        }
    }

    private async Task EvaluateAllCompanies(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountingDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        // Transaction-owned SQL Server application lock: only one API replica evaluates scheduled rules at a time.
        await db.Database.ExecuteSqlRawAsync(
            "DECLARE @lockResult int; EXEC @lockResult = sp_getapplock @Resource = N'Ashkan.SecurityDetectionWorker', @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 0; IF @lockResult < 0 THROW 57010, 'Security detection worker lock is held by another replica.', 1;",
            ct);
        var rules = await db.SecurityDetectionRules.AsNoTracking().Where(x => x.IsEnabled).ToListAsync(ct);
        foreach (var rule in rules)
        {
            var now = DateTime.UtcNow;
            var since = now.AddMinutes(-rule.WindowMinutes);
            var signals = await db.LoginSecurityEvents.AsNoTracking()
                .Where(x => x.CompanyId == rule.CompanyId && x.Outcome == "Failed" &&
                    x.OccurredAtUtc >= since && x.IpAddress != null)
                .GroupBy(x => x.IpAddress!)
                .Select(g => new { Ip = g.Key, Count = g.Count() })
                .Where(x => x.Count >= rule.Threshold).ToListAsync(ct);

            var created = 0;
            foreach (var signal in signals)
            {
                var title = $"Repeated failed logins from {signal.Ip}";
                var alreadyOpen = await db.SecurityIncidents.AnyAsync(x => x.CompanyId == rule.CompanyId &&
                    x.Title == title && x.Status != "Resolved" && x.CreatedAtUtc >= now.AddHours(-6), ct);
                if (alreadyOpen) continue;

                var source = new SecurityOperationsEvent
                {
                    CompanyId = rule.CompanyId, OccurredAtUtc = now, Category = "ThreatDetection",
                    EventType = "FailedLoginBurstDetected", Severity = rule.Severity,
                    Outcome = "Detected", RemoteIp = signal.Ip,
                    Details = $"Scheduled rule '{rule.Name}' detected {signal.Count} failed logins in {rule.WindowMinutes} minutes."
                };
                db.SecurityOperationsEvents.Add(source);
                var incident = new SecurityIncident { CompanyId = rule.CompanyId, SourceEventId = source.Id,
                    Title = title, Severity = rule.Severity, Status = "Open" };
                db.SecurityIncidents.Add(incident);
                await db.SaveChangesAsync(ct);
                created++;

                var admins = await db.CompanyMemberships.AsNoTracking()
                    .Where(x => x.CompanyId == rule.CompanyId && x.IsActive && x.Company.IsActive && x.Role == "CompanyAdmin")
                    .Select(x => x.UserId).Distinct().ToListAsync(ct);
                foreach (var adminId in admins)
                {
                    db.InAppNotifications.Add(new InAppNotification
                    {
                        CompanyId = rule.CompanyId, UserId = adminId, Category = "security",
                        Title = "Security threat detected",
                        Message = $"A {rule.Severity} alert was created for repeated failed logins from {signal.Ip}.",
                        ResourceType = "SecurityIncident", ResourceId = incident.Id
                    });
                }
                if (admins.Count > 0) await db.SaveChangesAsync(ct);
            }

            db.SecurityDetectionRuns.Add(new SecurityDetectionRun
            {
                CompanyId = rule.CompanyId, RuleId = rule.Id, StartedAtUtc = now,
                SignalsDetected = signals.Count, IncidentsCreated = created,
                Summary = $"Scheduled evaluation of {rule.Name}; {signals.Count} signal(s), {created} new incident(s)."
            });
            await db.SaveChangesAsync(ct);
        }
        await transaction.CommitAsync(ct);
    }
}
