using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;

namespace InterSanCarlos.Infrastructure.Email;

public sealed class SmtpAccountEmailSender : IAccountEmailSender
{
    private readonly EmailDeliveryOptions _options;

    public SmtpAccountEmailSender(
        IOptions<EmailDeliveryOptions> options)
    {
        _options = options.Value;
    }

    public async Task SendEmailConfirmationAsync(
        string recipientEmail,
        string recipientName,
        string confirmationUrl,
        CancellationToken cancellationToken = default)
    {
        await SendEmailAsync(
            recipientEmail,
            "Verifica tu correo en Inter San Carlos",
            BuildConfirmationEmailBody(
                recipientName,
                confirmationUrl),
            cancellationToken);
    }

    public async Task SendPasswordResetAsync(
        string recipientEmail,
        string recipientName,
        string resetUrl,
        CancellationToken cancellationToken = default)
    {
        await SendEmailAsync(
            recipientEmail,
            "Restablece tu contrasena en Inter San Carlos",
            BuildPasswordResetEmailBody(
                recipientName,
                resetUrl),
            cancellationToken);
    }

    private async Task SendEmailAsync(
        string recipientEmail,
        string subject,
        string htmlBody,
        CancellationToken cancellationToken)
    {
        var host = _options.Smtp.Host?.Trim();
        var fromAddress = _options.FromAddress?.Trim();

        if (string.IsNullOrWhiteSpace(host) ||
            string.IsNullOrWhiteSpace(fromAddress))
        {
            throw new InvalidOperationException(
                "La configuracion SMTP no esta completa para enviar correos de verificacion.");
        }

        using var message = new MailMessage
        {
            From = new MailAddress(
                fromAddress,
                _options.FromName.Trim()),
            Subject = subject,
            SubjectEncoding = System.Text.Encoding.UTF8,
            BodyEncoding = System.Text.Encoding.UTF8,
            IsBodyHtml = true,
            Body = htmlBody
        };

        message.To.Add(new MailAddress(recipientEmail));

        using var client = new SmtpClient(host, _options.Smtp.Port)
        {
            EnableSsl = _options.Smtp.EnableSsl
        };

        if (!string.IsNullOrWhiteSpace(_options.Smtp.UserName))
        {
            client.Credentials = new NetworkCredential(
                _options.Smtp.UserName,
                _options.Smtp.Password);
        }

        cancellationToken.ThrowIfCancellationRequested();
        await client.SendMailAsync(message, cancellationToken);
    }

    private static string BuildConfirmationEmailBody(
        string recipientName,
        string confirmationUrl)
    {
        var safeName = WebUtility.HtmlEncode(recipientName);
        var safeUrl = WebUtility.HtmlEncode(confirmationUrl);

        return
            "<!doctype html>" +
            "<html lang=\"es\"><body style=\"font-family:Segoe UI,Arial,sans-serif;" +
            "background:#07131a;color:#f5f7f8;padding:24px;\">" +
            "<div style=\"max-width:640px;margin:0 auto;background:#0d1d27;" +
            "border:1px solid rgba(221,181,88,.24);border-radius:20px;padding:28px;\">" +
            "<h1 style=\"margin:0 0 12px;color:#ddb558;\">Inter San Carlos</h1>" +
            "<p style=\"margin:0 0 16px;\">Hola " + safeName + ",</p>" +
            "<p style=\"margin:0 0 16px;line-height:1.6;\">" +
            "Gracias por registrarte. Para activar tu cuenta, verifica tu " +
            "correo electronico con el siguiente enlace:</p>" +
            "<p style=\"margin:24px 0;\">" +
            "<a href=\"" + safeUrl + "\" style=\"display:inline-block;" +
            "background:#ddb558;color:#081118;text-decoration:none;" +
            "padding:14px 18px;border-radius:12px;font-weight:700;\">" +
            "Verificar correo</a></p>" +
            "<p style=\"margin:0 0 12px;line-height:1.6;\">" +
            "Si el boton no funciona, copia y pega esta URL en tu navegador:</p>" +
            "<p style=\"margin:0;word-break:break-word;\">" + safeUrl + "</p>" +
            "</div></body></html>";
    }

    private static string BuildPasswordResetEmailBody(
        string recipientName,
        string resetUrl)
    {
        var safeName = WebUtility.HtmlEncode(recipientName);
        var safeUrl = WebUtility.HtmlEncode(resetUrl);

        return
            "<!doctype html>" +
            "<html lang=\"es\"><body style=\"font-family:Segoe UI,Arial,sans-serif;" +
            "background:#07131a;color:#f5f7f8;padding:24px;\">" +
            "<div style=\"max-width:640px;margin:0 auto;background:#0d1d27;" +
            "border:1px solid rgba(221,181,88,.24);border-radius:20px;padding:28px;\">" +
            "<h1 style=\"margin:0 0 12px;color:#ddb558;\">Inter San Carlos</h1>" +
            "<p style=\"margin:0 0 16px;\">Hola " + safeName + ",</p>" +
            "<p style=\"margin:0 0 16px;line-height:1.6;\">" +
            "Recibimos una solicitud para restablecer tu contrasena. " +
            "Usa el siguiente enlace para crear una nueva:</p>" +
            "<p style=\"margin:24px 0;\">" +
            "<a href=\"" + safeUrl + "\" style=\"display:inline-block;" +
            "background:#ddb558;color:#081118;text-decoration:none;" +
            "padding:14px 18px;border-radius:12px;font-weight:700;\">" +
            "Restablecer contrasena</a></p>" +
            "<p style=\"margin:0 0 12px;line-height:1.6;\">" +
            "Si no solicitaste este cambio, puedes ignorar este mensaje.</p>" +
            "<p style=\"margin:0;word-break:break-word;\">" + safeUrl + "</p>" +
            "</div></body></html>";
    }
}
