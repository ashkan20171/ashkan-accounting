namespace Ashkan.Accounting.Api.Notifications;

public sealed class EmailOptions
{
    // Supported transports: Smtp (default) and SendGrid.
    public string Provider { get; set; } = "Smtp";
    public string SendGridApiKey { get; set; } = string.Empty;
    public string SendGridApiBaseUrl { get; set; } = "https://api.sendgrid.com";
    // PEM public key displayed by SendGrid after Signed Event Webhook is enabled.
    public string SendGridEventWebhookPublicKey { get; set; } = string.Empty;
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public string UserName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FromAddress { get; set; } = string.Empty;
    public string FromName { get; set; } = "Ashkan Accounting";
    public bool EnableSsl { get; set; } = true;
    public int TimeoutSeconds { get; set; } = 20;
    // Shared SQL-backed limit across API instances.
    public int MaxSendsPerMinute { get; set; } = 20;
    // Configure a long random secret shared with the provider webhook adapter.
    public string ProviderWebhookSecret { get; set; } = string.Empty;
    public int ProviderWebhookToleranceSeconds { get; set; } = 300;
}
