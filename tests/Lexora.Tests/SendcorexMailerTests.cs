using System.Net;
using System.Net.Mail;
using System.Text.Json;
using Lexora.Infrastructure.Email;
using Xunit;

namespace Lexora.Tests;

public class SendcorexMailerTests
{
    [Fact]
    public async Task Sends_transactional_mail_with_tracking_off_and_stable_retry_keys()
    {
        using var handler = new TestHandler(HttpStatusCode.OK, """{"success":true}""");
        using var http = new HttpClient(handler);
        var mailer = new SendcorexMailer(http, Settings());
        const string body = "Review <this> PDF.\n\nhttps://lexora.example.test/sign#TEST";
        await mailer.SendAsync("reviewer@example.test", body, default);
        await mailer.SendAsync("reviewer@example.test", body, default);
        await mailer.SendUploadAsync("reviewer@example.test", body, default);

        Assert.Equal(handler.Keys[0], handler.Keys[1]);
        Assert.NotEqual(handler.Keys[0], handler.Keys[2]);
        using var document = JsonDocument.Parse(handler.Bodies[0]);
        var payload = document.RootElement;
        Assert.Equal("notifications@example.test", payload.GetProperty("from").GetString());
        Assert.Equal("reviewer@example.test", payload.GetProperty("to").GetString());
        Assert.True(payload.GetProperty("transactional").GetBoolean());
        Assert.False(payload.GetProperty("track_clicks").GetBoolean());
        Assert.False(payload.GetProperty("track_opens").GetBoolean());
        Assert.Contains("&lt;this&gt;", payload.GetProperty("body").GetString());
        Assert.Contains("href=\"https://lexora.example.test/sign#TEST\"", payload.GetProperty("body").GetString());
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, true)]
    [InlineData(HttpStatusCode.TooManyRequests, false)]
    [InlineData(HttpStatusCode.OK, false)]
    public async Task Failed_responses_do_not_expose_provider_details(HttpStatusCode status, bool permanent)
    {
        using var handler = new TestHandler(status, """{"success":false,"error":"private provider details"}""");
        using var http = new HttpClient(handler);
        var mailer = new SendcorexMailer(http, Settings());
        var error = await Assert.ThrowsAnyAsync<HttpRequestException>(
            () => mailer.SendAsync("reviewer@example.test", "Review this PDF.", default));
        Assert.Equal(permanent, error is EmailRejectedException);
        Assert.DoesNotContain("private provider details", error.Message);
    }

    private static SignatureEmailSettings Settings() => new()
    {
        Host = "",
        PublicOrigin = new Uri("https://lexora.example.test"),
        From = new MailAddress("notifications@example.test"),
        SendcorexApiKey = "test-key"
    };

    private sealed class TestHandler(HttpStatusCode status, string reply) : HttpMessageHandler
    {
        public List<string> Bodies { get; } = [];
        public List<string> Keys { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("https://mail.sendcorex.com/v3.0/send", request.RequestUri!.AbsoluteUri);
            Assert.Equal("Bearer test-key", Assert.Single(request.Headers.GetValues("Authorization")));
            Keys.Add(Assert.Single(request.Headers.GetValues("Idempotency-Key")));
            Bodies.Add(await request.Content!.ReadAsStringAsync(cancellationToken));
            return new HttpResponseMessage(status) { Content = new StringContent(reply) };
        }
    }
}
