using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using Ashkan.Accounting.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Ashkan.Accounting.Api.Security;

/// <summary>
/// Enforces company-level IP allowlists on authenticated company API routes.
/// Forwarded headers are deliberately not trusted here; configure trusted proxies
/// explicitly before enabling forwarded-header processing in production.
/// </summary>
public sealed class CompanyIpPolicyMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, AccountingDbContext db)
    {
        if (context.User.Identity?.IsAuthenticated == true &&
            context.Request.RouteValues.TryGetValue("companyId", out var rawCompanyId) &&
            Guid.TryParse(Convert.ToString(rawCompanyId), out var companyId))
        {
            var policy = await db.CompanyAccessPolicies.AsNoTracking()
                .Where(x => x.CompanyId == companyId)
                .Select(x => x.AllowedIpRangesJson)
                .FirstOrDefaultAsync(context.RequestAborted);

            var ranges = string.IsNullOrWhiteSpace(policy)
                ? Array.Empty<string>()
                : JsonSerializer.Deserialize<string[]>(policy) ?? Array.Empty<string>();

            if (ranges.Length > 0)
            {
                var remoteIp = context.Connection.RemoteIpAddress;
                if (remoteIp is null || !ranges.Any(range => Contains(range, remoteIp)))
                {
                    db.SecurityOperationsEvents.Add(new Ashkan.Accounting.Api.Identity.SecurityOperationsEvent
                    {
                        CompanyId = companyId,
                        UserId = Guid.TryParse(context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var userId) ? userId : null,
                        Category = "Access",
                        EventType = "CompanyIpPolicyDenied",
                        Severity = "High",
                        Outcome = "Denied",
                        RemoteIp = remoteIp?.ToString(),
                        RequestPath = context.Request.Path.Value,
                        Details = "Request denied by the configured company IP allowlist."
                    });
                    await db.SaveChangesAsync(context.RequestAborted);
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    context.Response.ContentType = "application/json";
                    await context.Response.WriteAsync(
                        """{"code":"ip_not_allowed","message":"This network is not permitted by the company access policy."}""",
                        context.RequestAborted);
                    return;
                }
            }
        }

        await next(context);
    }

    private static bool Contains(string cidr, IPAddress candidate)
    {
        var parts = cidr.Split('/', 2);
        if (!IPAddress.TryParse(parts[0], out var network)) return false;
        if (network.AddressFamily != candidate.AddressFamily)
        {
            if (network.AddressFamily == AddressFamily.InterNetwork &&
                candidate.IsIPv4MappedToIPv6)
                candidate = candidate.MapToIPv4();
            else if (candidate.AddressFamily == AddressFamily.InterNetwork &&
                     network.IsIPv4MappedToIPv6)
                network = network.MapToIPv4();
            else return false;
        }

        var prefix = parts.Length == 1
            ? network.GetAddressBytes().Length * 8
            : int.TryParse(parts[1], out var parsed) ? parsed : -1;
        var networkBytes = network.GetAddressBytes();
        var candidateBytes = candidate.GetAddressBytes();
        if (prefix < 0 || prefix > networkBytes.Length * 8) return false;

        var fullBytes = prefix / 8;
        var remainingBits = prefix % 8;
        for (var i = 0; i < fullBytes; i++)
            if (networkBytes[i] != candidateBytes[i]) return false;

        if (remainingBits == 0) return true;
        var mask = (byte)(0xFF << (8 - remainingBits));
        return (networkBytes[fullBytes] & mask) == (candidateBytes[fullBytes] & mask);
    }
}
