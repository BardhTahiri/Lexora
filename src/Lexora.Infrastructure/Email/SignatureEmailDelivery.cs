using System.Net.Mail;
using System.Security.Cryptography;
using Lexora.Infrastructure.Persistence;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Lexora.Infrastructure.Email;

public class SignatureEmailDelivery
{
    private readonly WorkspaceDb db;
    private readonly IDataProtector protector;
    private readonly SignatureEmailSettings settings;
    private readonly ISignatureMailer mailer;
    private readonly TimeProvider clock;
    private readonly ILogger<SignatureEmailDelivery> logger;

    public SignatureEmailDelivery(WorkspaceDb db, IDataProtectionProvider protection, SignatureEmailSettings settings,
        ISignatureMailer mailer, TimeProvider clock, ILogger<SignatureEmailDelivery> logger)
    {
        this.db = db;
        protector = protection.CreateProtector("Lexora.SignatureEmailOutbox.v1");
        this.settings = settings;
        this.mailer = mailer;
        this.clock = clock;
        this.logger = logger;
    }

    public async Task<bool> DeliverNextAsync(CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var now = clock.GetUtcNow();
        // Serialize with archive and revoke. Other workers can pick a different matter.
        var rows = await db.EmailOutbox.FromSqlInterpolated($"""
            SELECT e.* FROM "EmailOutbox" e
            JOIN "SignatureRequests" r ON r."Id" = e."SignatureRequestId"
            JOIN "Matters" m ON m."Id" = r."MatterId"
            WHERE e."NextAttemptAt" IS NULL OR e."NextAttemptAt" <= {now}
            ORDER BY e."CreatedAt", e."Id"
            LIMIT 1 FOR UPDATE OF m, e SKIP LOCKED
            """).ToListAsync(ct);
        var entry = rows.SingleOrDefault();
        if (entry is null) return false;

        var request = await db.SignatureRequests.SingleAsync(r => r.Id == entry.SignatureRequestId, ct);
        var archived = await db.Matters.AnyAsync(m => m.Id == request.MatterId && m.ArchivedAt != null, ct);
        if (archived || request.RevokedAt.HasValue || request.SignedAt.HasValue ||
            request.ExpiresAt <= clock.GetUtcNow() || request.SentAt.HasValue)
        {
            db.EmailOutbox.Remove(entry);
        }
        else
        {
            entry.Attempts++;
            try
            {
                var token = protector.Unprotect(entry.EncryptedToken);
                var link = new Uri(settings.PublicOrigin, "/sign#" + token);
                var body = $"The firm has invited you to review a document in Lexora.\n\n{link.AbsoluteUri}\n\n"
                    + $"This link expires at {request.ExpiresAt:yyyy-MM-dd HH:mm} UTC. Keep it private.";
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
                timeout.CancelAfter(TimeSpan.FromSeconds(10));
                await mailer.SendAsync(request.Email, body, timeout.Token);
                request.SentAt = clock.GetUtcNow();
                db.EmailOutbox.Remove(entry);
            }
            catch (Exception error) when (!ct.IsCancellationRequested && error is
                (SmtpException or HttpRequestException or IOException or FormatException or CryptographicException or OperationCanceledException))
            {
                // SMTP replies may contain recipient data. Do not log the exception or message body.
                logger.LogWarning("Signature email delivery attempt {Attempt} failed ({ErrorType}).", entry.Attempts, error.GetType().Name);
                if (entry.Attempts >= 3 || error is CryptographicException or FormatException or EmailRejectedException)
                {
                    request.DeliveryFailedAt = clock.GetUtcNow();
                    db.EmailOutbox.Remove(entry);
                }
                else
                {
                    entry.NextAttemptAt = clock.GetUtcNow().AddMinutes(entry.Attempts);
                }
            }
        }

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return true;
    }
}
