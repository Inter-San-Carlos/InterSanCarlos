namespace InterSanCarlos.Infrastructure.Email;

public interface IAccountEmailSender
{
    Task SendEmailConfirmationAsync(
        string recipientEmail,
        string recipientName,
        string confirmationUrl,
        CancellationToken cancellationToken = default);

    Task SendPasswordResetAsync(
        string recipientEmail,
        string recipientName,
        string resetUrl,
        CancellationToken cancellationToken = default);
}
