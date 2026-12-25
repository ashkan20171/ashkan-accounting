using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;

namespace Ashkan.Accounting.Api.Notifications;

public sealed record EmailSendResult(string Provider, string? ProviderMessageId);

public interface IEmailSender
{
    Task<EmailSendResult> SendAsync(string recipient, string subject, string htmlBody, string textBody, string correlationId, CancellationToken cancellationToken);
}

public sealed class SmtpEmailSender(IOptions<EmailOptions> options, ILogger<SmtpEmailSender> logger) : IEmailSender
{
    private readonly EmailOptions _settings = options.Value;

    public async Task<EmailSendResult> SendAsync(string recipient, string subject, string htmlBody, string textBody, string correlationId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_settings.Host) || string.IsNullOrWhiteSpace(_settings.FromAddress))
            throw new InvalidOperationException("SMTP host and sender address must be configured.");
        using var client = new SmtpClient(_settings.Host, _settings.Port)
        {
            EnableSsl = _settings.EnableSsl,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            Timeout = Math.Clamp(_settings.TimeoutSeconds, 5, 60)
        };
        if (!string.IsNullOrWhiteSpace(_settings.UserName))
            client.Credentials = new NetworkCredential(_settings.UserName, _settings.Password);

        using var mail = new MailMessage
        {
            From = new MailAddress(_settings.FromAddress, _settings.FromName),
            Subject = subject,
            Body = htmlBody,
            IsBodyHtml = true
        };
        mail.To.Add(new MailAddress(recipient));
        mail.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(textBody, null, "text/plain"));
        using var registration = cancellationToken.Register(() => client.SendAsyncCancel());
        await client.SendMailAsync(mail);
        logger.LogInformation("Email accepted by SMTP server for {Recipient}", recipient);
        return new EmailSendResult("Smtp", null);
    }
}
