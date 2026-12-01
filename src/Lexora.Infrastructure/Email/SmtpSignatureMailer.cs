using System.Net;
using System.Net.Mail;

namespace Lexora.Infrastructure.Email;

public interface ISignatureMailer
{
    Task SendAsync(string recipient, string body, CancellationToken ct);
    Task SendUploadAsync(string recipient, string body, CancellationToken ct) => SendAsync(recipient, body, ct);
}

public class SmtpSignatureMailer : ISignatureMailer
{
    private readonly SignatureEmailSettings settings;

    public SmtpSignatureMailer(SignatureEmailSettings settings) => this.settings = settings;

    public Task SendAsync(string recipient, string body, CancellationToken ct) =>
        SendAsync(recipient, "Lexora document review invitation", body, ct);

    public Task SendUploadAsync(string recipient, string body, CancellationToken ct) =>
        SendAsync(recipient, "Lexora PDF upload request", body, ct);

    private async Task SendAsync(string recipient, string subject, string body, CancellationToken ct)
    {
        using var message = new MailMessage(settings.From, new MailAddress(recipient))
        {
            Subject = subject,
            Body = body
        };
        using var smtp = new SmtpClient(settings.Host, settings.Port) { EnableSsl = settings.StartTls };
        if (!string.IsNullOrEmpty(settings.Username))
            smtp.Credentials = new NetworkCredential(settings.Username, settings.Password);
        await smtp.SendMailAsync(message, ct);
    }
}
