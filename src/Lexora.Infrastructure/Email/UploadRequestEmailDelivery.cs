using System.Net.Mail;
using System.Security.Cryptography;
using Lexora.Infrastructure.Persistence;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Lexora.Infrastructure.Email;

public class UploadRequestEmailDelivery(WorkspaceDb db, IDataProtectionProvider protection,
    SignatureEmailSettings settings, ISignatureMailer mailer, TimeProvider clock, ILogger<UploadRequestEmailDelivery> logger)
{
    public async Task<bool> DeliverNextAsync(CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var now = clock.GetUtcNow();
        var rows = await db.UploadRequests.FromSqlInterpolated($"""
            SELECT r.* FROM "UploadRequests" r
            JOIN "Matters" m ON m."Id" = r."MatterId"
            WHERE r."NextEmailAt" <= {now}
            ORDER BY r."NextEmailAt", r."Id"
            LIMIT 1 FOR UPDATE OF m, r SKIP LOCKED
            """).ToListAsync(ct);
        var request = rows.SingleOrDefault();
        if (request is null) return false;
        now = clock.GetUtcNow();
        var archived = await db.Matters.AnyAsync(m => m.Id == request.MatterId && m.ArchivedAt != null, ct);
        if (archived || request.RevokedAt != null || request.DocumentId != null || request.ExpiresAt <= now)
        {
            request.NextEmailAt = null;
        }
        else
        {
            request.EmailAttempts++;
            try
            {
                var token = protection.CreateProtector("Lexora.UploadRequestEmail.v1").Unprotect(request.EncryptedEmailToken!);
                var link = new Uri(settings.PublicOrigin, "/upload#" + token);
                var reminder = request.EmailSentAt != null;
                var introduction = reminder ? "The firm is still waiting for your PDF."
                    : request.CorrectsRequestId != null ? "The firm requested a corrected PDF."
                    : "The firm requested a PDF through Lexora.";
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
                timeout.CancelAfter(TimeSpan.FromSeconds(10));
                await mailer.SendUploadAsync(request.RecipientEmail!,
                    $"{introduction}\n\n{link.AbsoluteUri}\n\nThis link expires at {request.ExpiresAt:yyyy-MM-dd HH:mm} UTC. Keep it private.", timeout.Token);
                var sentAt = clock.GetUtcNow();
                if (reminder)
                {
                    request.ReminderSentAt = sentAt;
                    request.NextEmailAt = null;
                }
                else
                {
                    request.EmailSentAt = sentAt;
                    var followUp = sentAt.AddDays(3);
                    request.NextEmailAt = followUp < request.ExpiresAt ? followUp : null;
                }
                request.EmailAttempts = 0;
            }
            catch (Exception error) when (!ct.IsCancellationRequested && error is
                (SmtpException or HttpRequestException or IOException or FormatException or CryptographicException or OperationCanceledException))
            {
                logger.LogWarning("Upload email attempt {Attempt} failed ({ErrorType}).", request.EmailAttempts, error.GetType().Name);
                var retry = now.AddMinutes(request.EmailAttempts);
                if (request.EmailAttempts >= 3 || retry >= request.ExpiresAt || error is CryptographicException or FormatException or EmailRejectedException)
                {
                    request.EmailFailedAt = now;
                    request.NextEmailAt = null;
                }
                else request.NextEmailAt = retry;
            }
        }
        if (request.NextEmailAt is null) request.EncryptedEmailToken = null;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return true;
    }
}
