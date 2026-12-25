using System.Security.Cryptography;
using Microsoft.Extensions.Caching.Memory;

namespace Ashkan.Accounting.Api.Reporting;

public sealed record ReportViewerScope(Guid UserId, Guid CompanyId, Guid FiscalYearId);

public sealed class ReportViewerTicketService(IMemoryCache cache)
{
    private static readonly TimeSpan TicketLifetime = TimeSpan.FromMinutes(15);

    public string Create(ReportViewerScope scope)
    {
        var ticket = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');
        cache.Set(GetKey(ticket), scope, TicketLifetime);
        return ticket;
    }

    public bool TryGet(string ticket, out ReportViewerScope scope)
    {
        if (string.IsNullOrWhiteSpace(ticket) || ticket.Length > 128 || !cache.TryGetValue(GetKey(ticket), out scope!))
        {
            scope = null!;
            return false;
        }
        return true;
    }

    private static string GetKey(string ticket) => $"report-viewer:{ticket}";
}
