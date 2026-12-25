using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace Ashkan.Accounting.Api.Notifications;

/// <summary>SendGrid v3 Mail Send transport. A 202 response means accepted for processing, not delivered.</summary>
public sealed class SendGridEmailSender(
    IHttpClientFactory clients,
    IOptions<EmailOptions> options,
    ILogger<SendGridEmailSender> logger) : IEmailSender
{
    private readonly EmailOptions _settings = options.Value;

    public async Task<EmailSendResult> SendAsync(string recipient, string subject, string htmlBody, string textBody, string correlationId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_settings.SendGridApiKey))
            throw new InvalidOperationException("Email:SendGridApiKey must be configured when Email:Provider is SendGrid.");
        if (!System.Net.Mail.MailAddress.TryCreate(_settings.FromAddress, out _))
            throw new InvalidOperationException("A valid Email:FromAddress is required for SendGrid.");

        var baseUrl = string.IsNullOrWhiteSpace(_settings.SendGridApiBaseUrl)
            ? "https://api.sendgrid.com" : _settings.SendGridApiBaseUrl.TrimEnd('/');
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException("Email:SendGridApiBaseUrl must be an HTTPS URL.");

        var client = clients.CreateClient("sendgrid");
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(uri, "/v3/mail/send"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _settings.SendGridApiKey);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Content = JsonContent.Create(new
        {
            personalizations = new[] { new { to = new[] { new { email = recipient } }, custom_args = new { outboxMessageId = correlationId } } },
            from = new { email = _settings.FromAddress, name = _settings.FromName },
            subject,
            content = new[] {
                new { type = "text/plain", value = textBody },
                new { type = "text/html", value = htmlBody }
            }
        });

        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var detail = await response.Content.ReadAsStringAsync(cancellationToken);
            if (detail.Length > 1200) detail = detail[..1200];
            throw new HttpRequestException($"SendGrid rejected the email ({(int)response.StatusCode}): {detail}", null, response.StatusCode);
        }

        var messageId = response.Headers.TryGetValues("X-Message-Id", out var values)
            ? values.FirstOrDefault() : null;
        logger.LogInformation("SendGrid accepted email for {Recipient}; provider message id {MessageId}", recipient, messageId);
        return new EmailSendResult("SendGrid", messageId);
    }
}
