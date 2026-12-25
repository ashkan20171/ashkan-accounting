using System.Net;

namespace Ashkan.Accounting.Api.Notifications;

public sealed class EmailTemplateRenderer
{
    public (string Subject, string Html, string Text) Render(string language, string title, string message)
    {
        var fa = language.Equals("fa", StringComparison.OrdinalIgnoreCase);
        var safeTitle = WebUtility.HtmlEncode(title);
        var safeMessage = WebUtility.HtmlEncode(message).Replace("\\r\
", "<br>").Replace("\
", "<br>");
        var direction = fa ? "rtl" : "ltr";
        var greeting = fa ? "سلام،" : "Hello,";
        var footer = fa ? "این پیام به‌صورت خودکار از سامانه Ashkan Accounting ارسال شده است." :
            "This message was sent automatically by Ashkan Accounting.";
        var subject = title;
        var html = $@"<!doctype html><html lang=""{(fa ? "fa" : "en")}""><body style=""margin:0;padding:24px;background:#f4f6fa;font-family:Arial,sans-serif;direction:{direction};text-align:{(fa ? "right" : "left")}""><table role=""presentation"" style=""max-width:640px;margin:auto;background:#fff;border-radius:12px;padding:28px;width:100%""><tr><td><h2 style=""color:#17324d"">Ashkan Accounting</h2><p>{greeting}</p><h3>{safeTitle}</h3><p style=""line-height:1.8"">{safeMessage}</p><hr style=""border:0;border-top:1px solid #e5e9ef;margin:24px 0""><small style=""color:#687789"">{footer}</small></td></tr></table></body></html>";
        return (subject, html, $"{greeting}\
{title}\
\
{message}\
\
{footer}");
    }
}
