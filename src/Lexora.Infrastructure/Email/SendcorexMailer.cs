using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Lexora.Infrastructure.Email;

public class SendcorexMailer(HttpClient http, SignatureEmailSettings settings) : ISignatureMailer
{
    public Task SendAsync(string recipient, string body, CancellationToken ct) =>
        SendAsync(recipient, "Lexora document review invitation", body, ct);

    public Task SendUploadAsync(string recipient, string body, CancellationToken ct) =>
        SendAsync(recipient, "Lexora PDF upload request", body, ct);

    private async Task SendAsync(string recipient, string subject, string body, CancellationToken ct)
    {
        var payload = JsonContent.Create(new
        {
            to = recipient,
            from = settings.From.Address,
            senderName = "Lexora",
            subject,
            body = string.Concat(body.Split("\n\n").Select(ToParagraph)),
            transactional = true,
            track_opens = false,
            track_clicks = false
        });
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://mail.sendcorex.com/v3.0/send") { Content = payload };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.SendcorexApiKey);
        // The request token in the body distinguishes invitations, and reminder text distinguishes each send.
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(await payload.ReadAsStringAsync(ct)));
        request.Headers.Add("Idempotency-Key", Convert.ToHexString(hash));
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        if (!response.IsSuccessStatusCode)
        {
            var status = (int)response.StatusCode;
            if (status is >= 400 and < 500 && status is not (408 or 409 or 429))
                throw new EmailRejectedException(response.StatusCode);
            throw new HttpRequestException("Sendcorex did not accept the message.", null, response.StatusCode);
        }

        try
        {
            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var result = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            if (result.RootElement.ValueKind != JsonValueKind.Object ||
                !result.RootElement.TryGetProperty("success", out var success) || success.ValueKind != JsonValueKind.True)
                throw new HttpRequestException("Sendcorex did not confirm acceptance.");
        }
        catch (JsonException)
        {
            throw new HttpRequestException("Sendcorex returned an invalid acceptance response.");
        }
    }

    private static string ToParagraph(string text)
    {
        var escaped = WebUtility.HtmlEncode(text);
        return Uri.TryCreate(text, UriKind.Absolute, out var uri) && uri.Scheme is "https" or "http"
            ? $"<p><a href=\"{escaped}\">{escaped}</a></p>"
            : $"<p>{escaped}</p>";
    }
}

public class EmailRejectedException(HttpStatusCode statusCode)
    : HttpRequestException("Sendcorex rejected the message.", null, statusCode);
