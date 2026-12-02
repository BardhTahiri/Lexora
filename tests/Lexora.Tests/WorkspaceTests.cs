using System.Net;
using System.Net.Http.Json;
using System.Net.Mail;
using Lexora.Domain.DTOs;
using Lexora.Application.Service;
using Lexora.Domain.Matters;
using Lexora.Infrastructure.Dashboard;
using Lexora.Infrastructure.Email;
using Lexora.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using Xunit;

namespace Lexora.Tests;

[Trait("Category", "Postgres")]
public class WorkspaceTests(WorkspaceFixture fixture) : IClassFixture<WorkspaceFixture>
{
    private class DeliveryClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = WorkspaceFixture.SeedDate.AddMinutes(1);
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private class TestSignatureMailer : ISignatureMailer
    {
        public int Attempts { get; private set; }
        public bool Reject { get; set; }
        public string? Body { get; private set; }

        public Task SendAsync(string recipient, string body, CancellationToken ct)
        {
            Assert.Equal("jordan@example.test", recipient);
            Attempts++;
            if (Reject) throw new SmtpException("Test SMTP unavailable.");
            Body = body;
            return Task.CompletedTask;
        }
    }

    private class FixedClock(DateOnly today) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(today.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
    }

    private HttpClient Client() => fixture.App.CreateClient(new WebApplicationFactoryClientOptions
        { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });

    private static async Task<HttpResponseMessage> PostAsync(HttpClient client, string path, object? body = null, HttpMethod? method = null)
    {
        var csrf = await client.GetFromJsonAsync<CsrfToken>("/api/auth/csrf");
        using var request = new HttpRequestMessage(method ?? HttpMethod.Post, path);
        request.Headers.Add("X-CSRF-Token", csrf!.Token);
        if (body is not null) request.Content = JsonContent.Create(body);
        return await client.SendAsync(request);
    }

    [Fact]
    public async Task Documents_require_session_and_csrf_preserve_bytes_and_scope_access()
    {
        using var http = Client();
        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync($"/api/matters/{Guid.NewGuid()}/documents")).StatusCode);
        (await PostAsync(http, "/api/auth/login", new { email = DemoInitializer.Email, password = fixture.Password })).EnsureSuccessStatusCode();
        var client = (await http.GetFromJsonAsync<List<ClientDetails>>("/api/clients"))!.First();
        var opened = await PostAsync(http, $"/api/clients/{client.Id}/matters", new OpenMatterInput
            { Title = "Document test", Practice = "Property", Summary = "Fictional review" });
        opened.EnsureSuccessStatusCode();
        var matterId = await opened.Content.ReadFromJsonAsync<Guid>();
        var path = $"/api/matters/{matterId}/documents";
        var bytes = DocumentTests.Pdf();
        async Task<HttpResponseMessage> Upload(byte[] content, bool csrf = true, string? target = null)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, target ?? path);
            if (csrf) request.Headers.Add("X-CSRF-Token", (await http.GetFromJsonAsync<CsrfToken>("/api/auth/csrf"))!.Token);
            request.Content = new MultipartFormDataContent { { new ByteArrayContent(content), "file", "brief.pdf" } };
            return await http.SendAsync(request);
        }
        using var scope = fixture.App.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<WorkspaceDb>();
        try
        {
            Assert.Empty((await http.GetFromJsonAsync<DocumentPage>(path))!.Items);
            Assert.Equal(HttpStatusCode.BadRequest, (await Upload(bytes, false)).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await Upload("invalid"u8.ToArray())).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await http.GetAsync(path + "?page=0")).StatusCode);
            var uploaded = await Upload(bytes);
            Assert.Equal(HttpStatusCode.Created, uploaded.StatusCode);
            var document = (await uploaded.Content.ReadFromJsonAsync<DocumentDetails>())!;
            var stored = await db.Documents.AsNoTracking().SingleAsync(d => d.Id == document.Id);
            Assert.Equal(bytes, stored.Content);
            Assert.Equal(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)), stored.Sha256);
            Assert.Equal(document.Id, Assert.Single((await http.GetFromJsonAsync<DocumentPage>(path))!.Items).Id);
            var requestPath = path + "/" + document.Id + "/signature-requests";
            var recipient = new { signerName = "Jordan Example", email = "jordan@example.test" };
            Assert.Equal(HttpStatusCode.BadRequest, (await http.PostAsJsonAsync(requestPath, recipient)).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await PostAsync(http, requestPath, new { signerName = "", email = "invalid" })).StatusCode);
            var competingRequests = await Task.WhenAll(PostAsync(http, requestPath, recipient), PostAsync(http, requestPath, recipient));
            Assert.Single(competingRequests, r => r.StatusCode == HttpStatusCode.Created);
            Assert.Single(competingRequests, r => r.StatusCode == HttpStatusCode.Conflict);
            var prepared = (await http.GetFromJsonAsync<List<SignatureRequestDetails>>(requestPath))!.Single();
            var signatureActions = (await http.GetFromJsonAsync<WorkspaceDashboard>("/api/dashboard", WorkspaceFixture.ApiJson))!.PendingActions;
            Assert.Contains(Assert.Single(signatureActions, group => group.Kind == "signature").Items, item => item.Id == prepared.Id);
            Assert.Equal("Prepared", prepared.Status);
            Assert.Equal(document.Id, prepared.DocumentId);
            var requestRecord = await db.SignatureRequests.AsNoTracking().SingleAsync(r => r.Id == prepared.Id);
            Assert.Equal(64, requestRecord.TokenHash!.Length);
            var delivery = await db.EmailOutbox.AsNoTracking().SingleAsync(e => e.SignatureRequestId == prepared.Id);
            var token = scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>().CreateProtector("Lexora.SignatureEmailOutbox.v1").Unprotect(delivery.EncryptedToken);
            Assert.Equal(64, token.Length);
            Assert.Equal(requestRecord.TokenHash, Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Convert.FromHexString(token))));
            using var publicClient = Client();
            var inspectPath = "/api/public/signature/inspect";
            const string pdfPath = "/api/public/signature/pdf";
            Assert.Equal(HttpStatusCode.NotFound, (await publicClient.PostAsJsonAsync(pdfPath, new { token = new string('A', 64) })).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await publicClient.PostAsJsonAsync(inspectPath, new { token = "invalid" })).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await publicClient.PostAsJsonAsync(inspectPath, new { token = new string('A', 64) })).StatusCode);
            var inspection = await publicClient.PostAsJsonAsync(inspectPath, new { token });
            inspection.EnsureSuccessStatusCode();
            var previewDetails = (await inspection.Content.ReadFromJsonAsync<SignaturePreview>())!;
            Assert.Equal("Jordan Example", previewDetails.SignerName);
            Assert.Equal(1, previewDetails.Version);
            Assert.Null((await http.GetFromJsonAsync<List<SignatureRequestDetails>>(requestPath))!.Single().ViewedAt);
            Assert.True(inspection.Headers.CacheControl!.NoStore);
            Assert.DoesNotContain(requestRecord.TokenHash, delivery.EncryptedToken);
            Assert.DoesNotContain("Jordan Example", delivery.EncryptedToken);
            Assert.Equal(1, await db.EmailOutbox.CountAsync(e => e.SignatureRequestId == prepared.Id));
            Assert.Equal(TimeSpan.FromDays(7), requestRecord.ExpiresAt - requestRecord.CreatedAt);
            var revokePath = requestPath + "/" + prepared.Id + "/revoke";
            Assert.Equal(HttpStatusCode.BadRequest, (await http.PostAsync(revokePath, null)).StatusCode);
            (await PostAsync(http, revokePath)).EnsureSuccessStatusCode();
            Assert.Equal(HttpStatusCode.NotFound, (await publicClient.PostAsJsonAsync(inspectPath, new { token })).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await publicClient.PostAsJsonAsync("/api/public/signature/start", new { token })).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await publicClient.PostAsJsonAsync(pdfPath, new { token })).StatusCode);
            var revokedAt = await db.SignatureRequests.Where(r => r.Id == prepared.Id).Select(r => r.RevokedAt).SingleAsync();
            (await PostAsync(http, revokePath)).EnsureSuccessStatusCode();
            Assert.Equal(revokedAt, await db.SignatureRequests.Where(r => r.Id == prepared.Id).Select(r => r.RevokedAt).SingleAsync());
            Assert.Equal("Revoked", (await http.GetFromJsonAsync<List<SignatureRequestDetails>>(requestPath))!.Single().Status);
            (await PostAsync(http, requestPath, recipient)).EnsureSuccessStatusCode();
            await db.SignatureRequests.Where(r => r.DocumentId == document.Id && r.RevokedAt == null).ExecuteUpdateAsync(s => s
                .SetProperty(r => r.CreatedAt, WorkspaceFixture.SeedDate.AddDays(-8)).SetProperty(r => r.ExpiresAt, WorkspaceFixture.SeedDate.AddDays(-1)));
            Assert.Contains((await http.GetFromJsonAsync<List<SignatureRequestDetails>>(requestPath))!, r => r.Status == "Expired");
            var expired = await db.SignatureRequests.AsNoTracking().Where(r => r.DocumentId == document.Id && r.RevokedAt == null).Select(r => r.Id).SingleAsync();
            var expiredPayload = await db.EmailOutbox.AsNoTracking().Where(e => e.SignatureRequestId == expired).Select(e => e.EncryptedToken).SingleAsync();
            var expiredToken = scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>().CreateProtector("Lexora.SignatureEmailOutbox.v1").Unprotect(expiredPayload);
            Assert.Equal(HttpStatusCode.NotFound, (await publicClient.PostAsJsonAsync(inspectPath, new { token = expiredToken })).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await publicClient.PostAsJsonAsync(pdfPath, new { token = expiredToken })).StatusCode);
            Assert.Equal(HttpStatusCode.Created, (await PostAsync(http, requestPath, recipient)).StatusCode);
            var activePayload = await (from e in db.EmailOutbox
                join r in db.SignatureRequests on e.SignatureRequestId equals r.Id
                where r.DocumentId == document.Id && r.RevokedAt == null && r.ExpiresAt > WorkspaceFixture.SeedDate
                select e.EncryptedToken).SingleAsync();
            var activeToken = scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>()
                .CreateProtector("Lexora.SignatureEmailOutbox.v1").Unprotect(activePayload);
            Assert.Equal(document.Id, Assert.Single((await http.GetFromJsonAsync<DocumentPage>(path + "?search=%20BRIEF%20"))!.Items).Id);
            Assert.Empty((await http.GetFromJsonAsync<DocumentPage>(path + "?search=absent"))!.Items);
            Assert.Empty((await http.GetFromJsonAsync<DocumentPage>(path + "?search=%25"))!.Items);
            Assert.Empty((await http.GetFromJsonAsync<DocumentPage>(path + "?search=_"))!.Items);
            Assert.Equal(HttpStatusCode.BadRequest, (await http.GetAsync(path + "?search=" + new string('a', 161))).StatusCode);
            var preview = await http.GetAsync(path + "/" + document.Id);
            var renamePath = path + "/" + document.Id + "/name";
            Assert.Equal(HttpStatusCode.BadRequest, (await http.PutAsJsonAsync(renamePath, new { name = "renamed.pdf" })).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await PostAsync(http, renamePath, new { name = "../invalid.pdf" }, HttpMethod.Put)).StatusCode);
            Assert.Equal(HttpStatusCode.NoContent, (await PostAsync(http, renamePath, new { name = " renamed.pdf " }, HttpMethod.Put)).StatusCode);
            var renamed = await db.Documents.AsNoTracking().SingleAsync(d => d.Id == document.Id);
            Assert.Equal("renamed.pdf", renamed.Name);
            Assert.Equal(stored.Content, renamed.Content);
            Assert.Equal(stored.Sha256, renamed.Sha256);
            Assert.Equal("application/pdf", preview.Content.Headers.ContentType!.MediaType);
            Assert.True(preview.Headers.CacheControl!.NoStore);
            Assert.Contains("sandbox", preview.Headers.GetValues("Content-Security-Policy").Single());
            Assert.Equal(bytes, await preview.Content.ReadAsByteArrayAsync());
            var download = await http.GetAsync(path + "/" + document.Id + "?download=true");
            Assert.Equal("attachment", download.Content.Headers.ContentDisposition!.DispositionType);
            Assert.Equal(bytes, await download.Content.ReadAsByteArrayAsync());
            using var anonymous = Client();
            Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(requestPath)).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(path + "/" + document.Id)).StatusCode);
            var otherId = await db.Matters.Where(m => m.Id != matterId && m.ArchivedAt == null).Select(m => m.Id).FirstAsync();
            Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync($"/api/matters/{otherId}/documents/{document.Id}")).StatusCode);
            var wrongRequestPath = $"/api/matters/{otherId}/documents/{document.Id}/signature-requests";
            Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync(wrongRequestPath)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await PostAsync(http, wrongRequestPath, recipient)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await PostAsync(http, wrongRequestPath + "/" + prepared.Id + "/revoke")).StatusCode);
            for (var i = 0; i < 25; i++) db.Documents.Add(new MatterDocument { MatterId = matterId, Name = "earlier.pdf", Content = bytes, Sha256 = stored.Sha256, CreatedAt = WorkspaceFixture.SeedDate });
            await db.SaveChangesAsync();
            var first = (await http.GetFromJsonAsync<DocumentPage>(path))!;
            var second = (await http.GetFromJsonAsync<DocumentPage>(path + "?page=2"))!;
            Assert.Equal(25, first.Items.Count);
            Assert.True(first.HasNext);
            Assert.Single(second.Items);
            Assert.False(second.HasNext);
            Assert.Empty(first.Items.Select(d => d.Id).Intersect(second.Items.Select(d => d.Id)));
            var filtered = (await http.GetFromJsonAsync<DocumentPage>(path + "?search=EARLIER"))!;
            Assert.Equal(25, filtered.Items.Count);
            Assert.False(filtered.HasNext);
            Assert.Empty((await http.GetFromJsonAsync<DocumentPage>(path + "?search=earlier&page=2"))!.Items);
            var versionPath = path + "/" + document.Id + "/versions";
            Assert.Equal(HttpStatusCode.BadRequest, (await Upload(bytes, false, versionPath)).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await Upload("invalid"u8.ToArray(), true, versionPath)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await Upload(bytes, true, $"/api/matters/{otherId}/documents/{document.Id}/versions")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync($"/api/matters/{otherId}/documents/{document.Id}/versions")).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await http.GetAsync(versionPath + "?page=0")).StatusCode);
            var newBytes = DocumentTests.Pdf(2);
            var concurrent = await Task.WhenAll(Upload(newBytes, true, versionPath), Upload(newBytes, true, versionPath));
            foreach (var result in concurrent) Assert.Equal(HttpStatusCode.Created, result.StatusCode);
            var history = (await http.GetFromJsonAsync<DocumentPage>(versionPath))!;
            Assert.Equal(new[] { 3, 2, 1 }, history.Items.Select(v => v.Version));
            Assert.False(history.HasNext);
            Assert.Equal(document.Id, history.Items[2].Id);
            Assert.Equal(bytes, await http.GetByteArrayAsync(path + "/" + document.Id));
            Assert.Equal(newBytes, await http.GetByteArrayAsync(path + "/" + history.Items[0].Id));
            Assert.Equal(HttpStatusCode.NotFound, (await publicClient.PostAsJsonAsync("/api/public/signature/start", new { token = activeToken })).StatusCode);
            using var publicPdf = await publicClient.PostAsJsonAsync(pdfPath, new { token = activeToken });
            publicPdf.EnsureSuccessStatusCode();
            Assert.Equal("application/pdf", publicPdf.Content.Headers.ContentType!.MediaType);
            Assert.Equal("attachment", publicPdf.Content.Headers.ContentDisposition!.DispositionType);
            Assert.True(publicPdf.Headers.CacheControl!.NoStore);
            Assert.Equal(bytes, await publicPdf.Content.ReadAsByteArrayAsync());
            var firstViewed = (await http.GetFromJsonAsync<List<SignatureRequestDetails>>(requestPath))!.Single(r => r.Status == "Viewed").ViewedAt;
            Assert.NotNull(firstViewed);
            (await publicClient.PostAsJsonAsync(pdfPath, new { token = activeToken })).EnsureSuccessStatusCode();
            Assert.Equal(firstViewed, (await http.GetFromJsonAsync<List<SignatureRequestDetails>>(requestPath))!.Single(r => r.Status == "Viewed").ViewedAt);
            Assert.Equal(stored.Sha256, await db.Documents.Where(d => d.Id == document.Id).Select(d => d.Sha256).SingleAsync());
            Assert.Equal(HttpStatusCode.NotFound, (await PostAsync(http, renamePath, new { name = "old.pdf" }, HttpMethod.Put)).StatusCode);
            var latest = (await http.GetFromJsonAsync<DocumentPage>(path + "?search=brief"))!;
            Assert.Equal(history.Items[0].Id, Assert.Single(latest.Items).Id);
            Assert.All((await http.GetFromJsonAsync<List<SignatureRequestDetails>>(requestPath))!, r => Assert.Equal(document.Id, r.DocumentId));
            Assert.Empty((await http.GetFromJsonAsync<List<SignatureRequestDetails>>(path + "/" + history.Items[0].Id + "/signature-requests"))!);
            var deliveryClock = new DeliveryClock();
            var mailer = new TestSignatureMailer { Reject = true };
            async Task<bool> DeliverNext()
            {
                using var deliveryScope = fixture.App.Services.CreateScope();
                var services = deliveryScope.ServiceProvider;
                var settings = new SignatureEmailSettings
                {
                    PublicOrigin = new Uri("https://lexora.example"), Host = "smtp.example",
                    From = new MailAddress("invitations@lexora.example")
                };
                var worker = new SignatureEmailDelivery(services.GetRequiredService<WorkspaceDb>(),
                    services.GetRequiredService<IDataProtectionProvider>(), settings, mailer, deliveryClock,
                    NullLogger<SignatureEmailDelivery>.Instance);
                return await worker.DeliverNextAsync(CancellationToken.None);
            }

            // Two unusable entries are removed and the valid one is deferred on SMTP failure.
            while (await DeliverNext()) { }
            Assert.Equal(1, mailer.Attempts);
            var retry = await db.EmailOutbox.AsNoTracking().SingleAsync();
            Assert.Equal(1, retry.Attempts);
            Assert.Equal(deliveryClock.Now.AddMinutes(1), retry.NextAttemptAt);
            deliveryClock.Now = retry.NextAttemptAt!.Value;
            mailer.Reject = false;
            var workers = await Task.WhenAll(DeliverNext(), DeliverNext());
            Assert.Single(workers, delivered => delivered);
            Assert.Equal(2, mailer.Attempts);
            Assert.Contains("https://lexora.example/sign#" + activeToken, mailer.Body);
            Assert.Empty(await db.EmailOutbox.AsNoTracking().ToListAsync());
            var sent = Assert.Single((await http.GetFromJsonAsync<List<SignatureRequestDetails>>(requestPath))!, row => row.Status == "Viewed");
            Assert.Equal(deliveryClock.Now, sent.SentAt);
            var startPath = "/api/public/signature/start";
            var completePath = "/api/public/signature/complete";
            Assert.Equal(HttpStatusCode.NotFound, (await publicClient.PostAsJsonAsync(startPath, new { token = "bad" })).StatusCode);
            (await publicClient.PostAsJsonAsync(startPath, new { token = activeToken })).EnsureSuccessStatusCode();
            Assert.Equal("Started", Assert.Single((await http.GetFromJsonAsync<List<SignatureRequestDetails>>(requestPath))!, r => r.Id == sent.Id).Status);
            Assert.Equal(HttpStatusCode.BadRequest, (await publicClient.PostAsJsonAsync(completePath,
                new { token = activeToken, signerName = "Jordan Example", typedSignature = "Jordan Example", consent = false })).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await publicClient.PostAsJsonAsync(completePath,
                new { token = activeToken, signerName = "Someone Else", typedSignature = "Someone Else", consent = true })).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await publicClient.PostAsJsonAsync(completePath,
                new { token = activeToken, signerName = "Jordan Example", typedSignature = "X", consent = true })).StatusCode);
            Assert.NotEmpty(new SignedPdfBuilder().Build(bytes, "Jordan Example", "Jordan Example", deliveryClock.Now, stored.Sha256));
            var completions = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => publicClient.PostAsJsonAsync(completePath,
                new { token = activeToken, signerName = "Jordan Example", typedSignature = "Jordan Example", consent = true })));
            Assert.Single(completions, response => response.StatusCode == HttpStatusCode.NoContent);
            Assert.Single(completions, response => response.StatusCode == HttpStatusCode.Conflict);
            signatureActions = (await http.GetFromJsonAsync<WorkspaceDashboard>("/api/dashboard", WorkspaceFixture.ApiJson))!.PendingActions;
            Assert.DoesNotContain(Assert.Single(signatureActions, group => group.Kind == "signature").Items, item => item.Id == sent.Id);
            var signingNotice = Assert.Single((await http.GetFromJsonAsync<AdminNotificationPage>(
                $"/api/notifications?matterId={matterId}"))!.Items);
            Assert.Equal("client-signed", signingNotice.Kind);
            var activity = (await http.GetFromJsonAsync<MatterActivityPage>($"/api/matters/{matterId}/activity"))!;
            Assert.Single(activity.Items, item => item.Kind == "document-uploaded");
            Assert.Single(activity.Items, item => item.Kind == "document-renamed");
            Assert.Equal(2, activity.Items.Count(item => item.Kind == "document-version-added"));
            Assert.Single(activity.Items, item => item.Kind == "client-signed");
            Assert.Equal("Signed", Assert.Single((await http.GetFromJsonAsync<List<SignatureRequestDetails>>(requestPath))!, r => r.Id == sent.Id).Status);
            var signedPdf = await http.GetAsync(requestPath + "/" + sent.Id + "/signed-pdf");
            signedPdf.EnsureSuccessStatusCode();
            var signedBytes = await signedPdf.Content.ReadAsByteArrayAsync();
            Assert.NotEqual(bytes, signedBytes);
            using (var signedStream = new MemoryStream(signedBytes))
            using (var signedDocument = PdfSharp.Pdf.IO.PdfReader.Open(signedStream, PdfSharp.Pdf.IO.PdfDocumentOpenMode.Import))
                Assert.Equal(2, signedDocument.PageCount);
            Assert.Equal(bytes, await http.GetByteArrayAsync(path + "/" + document.Id));
            var signedRecord = await db.SignedRecords.AsNoTracking().SingleAsync(r => r.SignatureRequestId == sent.Id);
            Assert.Equal(stored.Sha256, signedRecord.OriginalSha256);
            Assert.Equal(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(signedBytes)), signedRecord.SignedSha256);
            Assert.Equal(HttpStatusCode.Conflict, (await PostAsync(http, requestPath, recipient)).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await publicClient.GetAsync(requestPath + "/" + sent.Id + "/signed-pdf")).StatusCode);

            var latestRequestPath = path + "/" + history.Items[0].Id + "/signature-requests";
            (await PostAsync(http, latestRequestPath, recipient)).EnsureSuccessStatusCode();
            mailer.Reject = true;
            for (var attempt = 0; attempt < 3; attempt++)
            {
                Assert.True(await DeliverNext());
                deliveryClock.Now = deliveryClock.Now.AddMinutes(3);
            }
            Assert.Equal(5, mailer.Attempts);
            Assert.Empty(await db.EmailOutbox.AsNoTracking().ToListAsync());
            Assert.Equal("Delivery failed", Assert.Single((await http.GetFromJsonAsync<List<SignatureRequestDetails>>(latestRequestPath))!).Status);
            (await PostAsync(http, $"/api/matters/{matterId}/archive")).EnsureSuccessStatusCode();
            Assert.Equal(HttpStatusCode.NotFound, (await publicClient.PostAsJsonAsync(pdfPath, new { token = activeToken })).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync(versionPath)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await Upload(newBytes, true, versionPath)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await Upload(bytes)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync(path)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync(path + "/" + document.Id)).StatusCode);
            Assert.Equal(28, await db.Documents.CountAsync(d => d.MatterId == matterId));
            Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync(requestPath)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await PostAsync(http, requestPath, recipient)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await PostAsync(http, revokePath)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await PostAsync(http, renamePath, new { name = "late.pdf" }, HttpMethod.Put)).StatusCode);
        }
        finally
        {
            await db.EmailOutbox.Where(e => db.SignatureRequests.Any(r => r.Id == e.SignatureRequestId && r.MatterId == matterId)).ExecuteDeleteAsync();
            await db.SignedRecords.Where(r => r.MatterId == matterId).ExecuteDeleteAsync();
            await db.AdminNotifications.Where(r => r.MatterId == matterId).ExecuteDeleteAsync();
            await db.MatterActivities.Where(r => r.MatterId == matterId).ExecuteDeleteAsync();
            await db.SignatureRequests.Where(r => r.MatterId == matterId).ExecuteDeleteAsync();
            await db.Documents.Where(d => d.MatterId == matterId).ExecuteDeleteAsync();
            await db.Matters.Where(m => m.Id == matterId).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task Notes_record_session_author_and_persist_without_cross_matter_leaks()
    {
        using var http = Client();
        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync($"/api/matters/{Guid.NewGuid()}/notes")).StatusCode);
        (await PostAsync(http, "/api/auth/login", new { email = DemoInitializer.Email, password = fixture.Password })).EnsureSuccessStatusCode();
        var client = (await http.GetFromJsonAsync<List<ClientDetails>>("/api/clients"))!.First();
        var opened = await PostAsync(http, $"/api/clients/{client.Id}/matters", new OpenMatterInput
            { Title = "Notes test", Practice = "Property", Summary = "Fictional review" });
        opened.EnsureSuccessStatusCode();
        var matterId = await opened.Content.ReadFromJsonAsync<Guid>();
        var path = $"/api/matters/{matterId}/notes";
        using var scope = fixture.App.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<WorkspaceDb>();
        try
        {
            Assert.Empty((await http.GetFromJsonAsync<MatterNotePage>(path))!.Items);
            Assert.Equal(HttpStatusCode.BadRequest, (await http.PostAsJsonAsync(path, new { body = "Review" })).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await PostAsync(http, path, new { body = " " })).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await PostAsync(http, path, new { body = new string('x', 4001) })).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await http.GetAsync(path + "?page=0")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await PostAsync(http, $"/api/matters/{Guid.NewGuid()}/notes", new { body = "Review" })).StatusCode);
            var response = await PostAsync(http, path, new { body = " First line\n<script>literal text</script> ", authorName = "Forged", authorId = Guid.NewGuid(), createdAt = "2000-01-01T00:00:00Z" });
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var note = (await response.Content.ReadFromJsonAsync<MatterNoteDetails>())!;
            Assert.Equal("Avery Morgan", note.AuthorName);
            Assert.Equal("First line\n<script>literal text</script>", note.Body);
            Assert.True(note.CreatedAt >= WorkspaceFixture.SeedDate);
            var stored = await db.MatterNotes.AsNoTracking().SingleAsync(n => n.Id == note.Id);
            Assert.Equal(await db.Users.Where(u => u.Email == DemoInitializer.Email).Select(u => u.Id).SingleAsync(), stored.AuthorId);
            var listing = await http.GetAsync(path);
            Assert.True(listing.Headers.CacheControl?.NoStore);
            Assert.Equal(note.Id, Assert.Single((await listing.Content.ReadFromJsonAsync<MatterNotePage>())!.Items).Id);
            var otherId = await db.Matters.Where(m => m.Id != matterId && m.ArchivedAt == null).Select(m => m.Id).FirstAsync();
            Assert.DoesNotContain(note.Id, (await http.GetFromJsonAsync<MatterNotePage>($"/api/matters/{otherId}/notes"))!.Items.Select(n => n.Id));
            for (var i = 0; i < 25; i++) db.MatterNotes.Add(new MatterNote(matterId, stored.AuthorId, stored.AuthorName, $"Earlier note {i}", WorkspaceFixture.SeedDate));
            await db.SaveChangesAsync();
            var first = (await http.GetFromJsonAsync<MatterNotePage>(path))!;
            var second = (await http.GetFromJsonAsync<MatterNotePage>(path + "?page=2"))!;
            Assert.Equal(25, first.Items.Count);
            Assert.True(first.HasNext);
            Assert.Single(second.Items);
            Assert.False(second.HasNext);
            Assert.Empty(first.Items.Select(n => n.Id).Intersect(second.Items.Select(n => n.Id)));
            (await PostAsync(http, $"/api/matters/{matterId}/archive")).EnsureSuccessStatusCode();
            Assert.Equal(HttpStatusCode.NotFound, (await PostAsync(http, path, new { body = "Too late" })).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync(path)).StatusCode);
            Assert.Equal(26, await db.MatterNotes.CountAsync(n => n.MatterId == matterId));
        }
        finally
        {
            await db.MatterNotes.Where(n => n.MatterId == matterId).ExecuteDeleteAsync();
            await db.Matters.Where(m => m.Id == matterId).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task Matter_tasks_are_persisted_scoped_and_protected_from_archived_writes()
    {
        using var http = Client();
        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync($"/api/matters/{Guid.NewGuid()}/tasks")).StatusCode);
        (await PostAsync(http, "/api/auth/login", new { email = DemoInitializer.Email, password = fixture.Password })).EnsureSuccessStatusCode();
        var client = (await http.GetFromJsonAsync<List<ClientDetails>>("/api/clients"))!.First();
        var created = await PostAsync(http, $"/api/clients/{client.Id}/matters", new OpenMatterInput
            { Title = "Task test", Practice = "Property", Summary = "Fictional review" });
        var matterId = await created.Content.ReadFromJsonAsync<Guid>();
        var path = $"/api/matters/{matterId}/tasks";
        using var scope = fixture.App.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<WorkspaceDb>();
        try
        {
            Assert.Empty((await http.GetFromJsonAsync<MatterTaskPage>(path))!.Items);
            Assert.Equal(HttpStatusCode.BadRequest, (await http.PostAsJsonAsync(path, new { title = "Review" })).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await PostAsync(http, path, new { title = " " })).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await http.GetAsync(path + "?page=0")).StatusCode);
            var response = await PostAsync(http, path, new { title = " Review draft ", dueDate = "2030-06-18" });
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var task = (await response.Content.ReadFromJsonAsync<MatterTaskDetails>())!;
            Assert.Equal("Review draft", task.Title);
            Assert.Equal(new DateOnly(2030, 6, 18), task.DueDate);
            Assert.Equal(task.Id, Assert.Single((await http.GetFromJsonAsync<MatterTaskPage>(path))!.Items).Id);
            async Task<PendingActionGroup> PendingTasks() => Assert.Single(
                (await http.GetFromJsonAsync<WorkspaceDashboard>("/api/dashboard", WorkspaceFixture.ApiJson))!.PendingActions, group => group.Kind == "task");
            Assert.Contains((await PendingTasks()).Items, item => item.Id == task.Id && item.DueDate == task.DueDate);
            var completion = path + $"/{task.Id}/completion";
            Assert.Equal(HttpStatusCode.BadRequest, (await PostAsync(http, completion, new { }, HttpMethod.Put)).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await http.PutAsJsonAsync(completion, new { completed = true })).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await PostAsync(http, $"/api/matters/{Guid.NewGuid()}/tasks/{task.Id}/completion", new { completed = true }, HttpMethod.Put)).StatusCode);
            var otherMatterId = await db.Matters.Where(m => m.Id != matterId && m.ArchivedAt == null).Select(m => m.Id).FirstAsync();
            Assert.Equal(HttpStatusCode.NotFound, (await PostAsync(http, $"/api/matters/{otherMatterId}/tasks/{task.Id}/completion", new { completed = true }, HttpMethod.Put)).StatusCode);
            Assert.Equal(HttpStatusCode.NoContent, (await PostAsync(http, completion, new { completed = true }, HttpMethod.Put)).StatusCode);
            var completedAt = await db.MatterTasks.Where(t => t.Id == task.Id).Select(t => t.CompletedAt).SingleAsync();
            Assert.NotNull(completedAt);
            Assert.DoesNotContain((await PendingTasks()).Items, item => item.Id == task.Id);
            Assert.Equal(HttpStatusCode.NoContent, (await PostAsync(http, completion, new { completed = true }, HttpMethod.Put)).StatusCode);
            Assert.Equal(completedAt, await db.MatterTasks.Where(t => t.Id == task.Id).Select(t => t.CompletedAt).SingleAsync());
            Assert.Equal(HttpStatusCode.NoContent, (await PostAsync(http, completion, new { completed = false }, HttpMethod.Put)).StatusCode);
            Assert.Null(await db.MatterTasks.Where(t => t.Id == task.Id).Select(t => t.CompletedAt).SingleAsync());
            var activity = (await http.GetFromJsonAsync<MatterActivityPage>($"/api/matters/{matterId}/activity"))!;
            Assert.Equal(new[] { "task-reopened", "task-completed", "task-added" }, activity.Items.Select(item => item.Kind));
            Assert.All(activity.Items, item => Assert.Equal(task.Title, item.Label));
            for (var i = 0; i < 25; i++)
                db.MatterTasks.Add(new MatterTask(matterId, $"Page task {i}", null, WorkspaceFixture.SeedDate));
            await db.SaveChangesAsync();
            var firstPage = (await http.GetFromJsonAsync<MatterTaskPage>(path))!;
            var secondPage = (await http.GetFromJsonAsync<MatterTaskPage>(path + "?page=2"))!;
            Assert.Equal(25, firstPage.Items.Count);
            Assert.True(firstPage.HasNext);
            Assert.Single(secondPage.Items);
            Assert.False(secondPage.HasNext);
            Assert.Empty(firstPage.Items.Select(t => t.Id).Intersect(secondPage.Items.Select(t => t.Id)));
            (await PostAsync(http, $"/api/matters/{matterId}/archive")).EnsureSuccessStatusCode();
            Assert.Equal(HttpStatusCode.NotFound, (await PostAsync(http, path, new { title = "Too late" })).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await PostAsync(http, completion, new { completed = true }, HttpMethod.Put)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync(path)).StatusCode);
            Assert.Equal(26, await db.MatterTasks.CountAsync(t => t.MatterId == matterId));
        }
        finally
        {
            await db.MatterTasks.Where(t => t.MatterId == matterId).ExecuteDeleteAsync();
            await db.MatterActivities.Where(a => a.MatterId == matterId).ExecuteDeleteAsync();
            await db.Matters.Where(m => m.Id == matterId).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task Opening_matter_checks_client_deadline_and_csrf_then_persists()
    {
        using var http = Client();
        var login = await PostAsync(http, "/api/auth/login", new { email = DemoInitializer.Email, password = fixture.Password });
        login.EnsureSuccessStatusCode();
        var client = (await http.GetFromJsonAsync<List<ClientDetails>>("/api/clients"))!.First();
        var path = $"/api/clients/{client.Id}/matters";
        var input = new OpenMatterInput { Title = " Test file ", Practice = "Property", Summary = "Lease review." };
        Assert.Equal(HttpStatusCode.BadRequest, (await http.PostAsJsonAsync(path, input)).StatusCode);
        input.Deadline = new DateOnly(2000, 1, 1);
        Assert.Equal(HttpStatusCode.BadRequest, (await PostAsync(http, path, input)).StatusCode);
        input.Deadline = null;
        Assert.Equal(HttpStatusCode.NotFound, (await PostAsync(http, $"/api/clients/{Guid.NewGuid()}/matters", input)).StatusCode);
        var response = await PostAsync(http, path, input);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var id = await response.Content.ReadFromJsonAsync<Guid>();
        using var scope = fixture.App.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<WorkspaceDb>();
        try
        {
            var matter = await db.Matters.AsNoTracking().SingleAsync(m => m.Id == id);
            Assert.Equal(client.Id, matter.ClientId);
            Assert.Equal("Test file", matter.Title);
            Assert.Equal(MatterStatus.Open, matter.Status);
            Assert.Null(matter.Deadline);
            var editPath = $"/api/matters/{id}";
            using (var anonymous = Client())
                Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(editPath)).StatusCode);
            using var detail = System.Text.Json.JsonDocument.Parse(await http.GetStringAsync(editPath));
            Assert.Equal(id, detail.RootElement.GetProperty("id").GetGuid());
            Assert.Equal(client.Name, detail.RootElement.GetProperty("client").GetString());
            Assert.Equal("open", detail.RootElement.GetProperty("status").GetString());
            var update = new EditMatterInput { Title = "Revised file", Practice = "Corporate", Summary = "Updated brief",
                Status = MatterStatus.InReview, Priority = MatterPriority.High, Deadline = new DateOnly(2000, 1, 1) };
            Assert.Equal(HttpStatusCode.BadRequest, (await http.PutAsJsonAsync(editPath, update)).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await PostAsync(http, editPath, update, HttpMethod.Put)).StatusCode);
            update.Deadline = null;
            Assert.Equal(HttpStatusCode.NoContent, (await PostAsync(http, editPath, update, HttpMethod.Put)).StatusCode);
            var revised = await db.Matters.AsNoTracking().SingleAsync(m => m.Id == id);
            Assert.Equal(update.Title, revised.Title);
            Assert.Equal(MatterStatus.InReview, revised.Status);
            Assert.Equal(MatterPriority.High, revised.Priority);
            Assert.Equal(matter.Reference, revised.Reference);
            Assert.Equal(matter.ClientId, revised.ClientId);
            var archivePath = editPath + "/archive";
            Assert.Equal(HttpStatusCode.NotFound,
                (await PostAsync(http, $"/api/matters/{Guid.NewGuid()}/archive")).StatusCode);
            var search = "/api/matters?search=REVISED&status=InReview";
            var matches = await http.GetStreamAsync(search);
            using (var result = await System.Text.Json.JsonDocument.ParseAsync(matches))
            {
                var item = Assert.Single(result.RootElement.GetProperty("items").EnumerateArray());
                Assert.Equal(id, item.GetProperty("id").GetGuid());
                Assert.False(result.RootElement.GetProperty("hasNext").GetBoolean());
            }
            Assert.DoesNotContain(id.ToString(), await http.GetStringAsync("/api/matters?search=revised&status=Closed"));
            Assert.Equal(HttpStatusCode.BadRequest, (await http.GetAsync("/api/matters?page=0")).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await http.PostAsync(archivePath, null)).StatusCode);
            Assert.Equal(HttpStatusCode.NoContent, (await PostAsync(http, archivePath)).StatusCode);
            var archived = await db.Matters.AsNoTracking().SingleAsync(m => m.Id == id);
            Assert.NotNull(archived.ArchivedAt);
            Assert.DoesNotContain(id.ToString(), await http.GetStringAsync(search));
            Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync(editPath)).StatusCode);
            Assert.Equal(revised.Status, archived.Status);
            Assert.Equal(HttpStatusCode.NoContent, (await PostAsync(http, archivePath)).StatusCode);
            Assert.Equal(archived.ArchivedAt, await db.Matters.Where(m => m.Id == id).Select(m => m.ArchivedAt).SingleAsync());
            Assert.Equal(HttpStatusCode.NotFound, (await PostAsync(http, editPath, update, HttpMethod.Put)).StatusCode);
            var dashboard = await http.GetStringAsync("/api/dashboard");
            Assert.DoesNotContain(id.ToString(), dashboard);
        }
        finally { await db.Matters.Where(m => m.Id == id).ExecuteDeleteAsync(); }
    }

    [Fact]
    public async Task Register_pages_matching_client_matters_in_stable_order()
    {
        using var http = Client();
        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync("/api/matters")).StatusCode);
        (await PostAsync(http, "/api/auth/login", new { email = DemoInitializer.Email, password = fixture.Password })).EnsureSuccessStatusCode();
        using var scope = fixture.App.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<WorkspaceDb>();
        var client = new Client("Pagination Studio");
        for (var i = 0; i < 26; i++)
            db.Matters.Add(new Matter(client, $"PAGE-{i:D2}", "Lease", "Property", "Review",
                MatterStatus.Open, i == 25 ? MatterPriority.High : MatterPriority.Normal, WorkspaceFixture.SeedDate, null));
        await db.SaveChangesAsync();
        try
        {
            using var first = System.Text.Json.JsonDocument.Parse(await http.GetStringAsync("/api/matters?search=pagination"));
            Assert.True(first.RootElement.GetProperty("hasNext").GetBoolean());
            Assert.Equal(25, first.RootElement.GetProperty("items").GetArrayLength());
            using var last = System.Text.Json.JsonDocument.Parse(await http.GetStringAsync("/api/matters?search=page-&page=2"));
            Assert.False(last.RootElement.GetProperty("hasNext").GetBoolean());
            Assert.Equal("PAGE-25", Assert.Single(last.RootElement.GetProperty("items").EnumerateArray()).GetProperty("reference").GetString());
            using var high = System.Text.Json.JsonDocument.Parse(
                await http.GetStringAsync("/api/matters?search=pagination&priority=High&sort=Title"));
            Assert.Equal("PAGE-25", Assert.Single(high.RootElement.GetProperty("items").EnumerateArray()).GetProperty("reference").GetString());
            Assert.False(high.RootElement.GetProperty("hasNext").GetBoolean());
            Assert.Equal(HttpStatusCode.BadRequest, (await http.GetAsync("/api/matters?sort=invalid")).StatusCode);
        }
        finally
        {
            await db.Matters.Where(m => m.ClientId == client.Id).ExecuteDeleteAsync();
            await db.Clients.Where(c => c.Id == client.Id).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task Client_directory_persists_edits_and_checks_input_and_csrf()
    {
        using var http = Client();
        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync("/api/clients")).StatusCode);
        var login = await PostAsync(http, "/api/auth/login", new { email = DemoInitializer.Email, password = fixture.Password });
        login.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.BadRequest, (await PostAsync(http, "/api/clients", new { name = " " })).StatusCode);
        var response = await PostAsync(http, "/api/clients", new { name = " Temporary Studio " });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = (await response.Content.ReadFromJsonAsync<ClientDetails>())!;
        try
        {
            Assert.Equal("Temporary Studio", created.Name);
            var path = "/api/clients/" + created.Id;
            var edit = new { name = "Updated Studio" };
            Assert.Equal(HttpStatusCode.BadRequest, (await http.PutAsJsonAsync(path, edit)).StatusCode);
            Assert.Equal(HttpStatusCode.NoContent, (await PostAsync(http, path, edit, HttpMethod.Put)).StatusCode);
            var matches = await http.GetFromJsonAsync<List<ClientDetails>>("/api/clients?search=UPDATED");
            Assert.Equal(created.Id, Assert.Single(matches!).Id);
            Assert.Equal(HttpStatusCode.NotFound, (await PostAsync(http, "/api/clients/" + Guid.NewGuid(), edit, HttpMethod.Put)).StatusCode);
        }
        finally
        {
            using var scope = fixture.App.Services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<WorkspaceDb>().Clients.Where(c => c.Id == created.Id).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task Sign_in_refresh_and_sign_out_use_protected_session()
    {
        using var client = Client();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/dashboard")).StatusCode);
        var credentials = new { email = DemoInitializer.Email, password = fixture.Password };
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/auth/login", credentials)).StatusCode);
        var login = await PostAsync(client, "/api/auth/login", credentials);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var cookie = Assert.Single(login.Headers.GetValues("Set-Cookie"), s => s.StartsWith("Lexora.Session="));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
        var profile = await client.GetFromJsonAsync<AdminProfile>("/api/auth/session");
        Assert.Equal("Avery Morgan", profile!.DisplayName);

        var response = await client.GetAsync("/api/dashboard");
        Assert.True(response.Headers.CacheControl?.NoStore);
        var board = await response.Content.ReadFromJsonAsync<WorkspaceDashboard>(WorkspaceFixture.ApiJson);
        Assert.Equal(5, board!.Clients);
        Assert.Equal(5, board.OpenMatters);
        Assert.Equal(3, board.DueInSevenDays);
        Assert.Equal(6, board.RecentMatters.Select(m => m.Id).Distinct().Count());
        Assert.Equal("Orchard land transfer", board.UpcomingDeadlines[0].Title);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync("/api/auth/logout", null)).StatusCode);
        using var otherSession = Client();
        Assert.Equal(HttpStatusCode.OK, (await PostAsync(otherSession, "/api/auth/login", credentials)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await PostAsync(client, "/api/auth/logout")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/session")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await otherSession.GetAsync("/api/dashboard")).StatusCode);
    }

    [Fact]
    public async Task OpenApi_describes_cookie_authorization_and_csrf_header()
    {
        using var client = Client();
        var document = await client.GetFromJsonAsync<System.Text.Json.JsonElement>("/swagger/v1/swagger.json");
        var paths = document.GetProperty("paths");
        Assert.True(paths.GetProperty("/api/dashboard").GetProperty("get").GetProperty("responses").TryGetProperty("200", out _));
        var create = paths.GetProperty("/api/clients").GetProperty("post").GetProperty("responses");
        Assert.EndsWith("/ClientDetails", create.GetProperty("201").GetProperty("content").GetProperty("application/json").GetProperty("schema").GetProperty("$ref").GetString());
        Assert.True(create.TryGetProperty("400", out _));
        var edit = paths.GetProperty("/api/matters/{id}").GetProperty("put").GetProperty("responses");
        Assert.True(edit.TryGetProperty("204", out _));
        Assert.True(edit.TryGetProperty("404", out _));
        var archive = paths.GetProperty("/api/matters/{id}/archive").GetProperty("post").GetProperty("responses");
        Assert.True(archive.TryGetProperty("204", out _));
        Assert.True(archive.TryGetProperty("404", out _));
        var search = paths.GetProperty("/api/matters").GetProperty("get").GetProperty("responses");
        Assert.EndsWith("/MatterPage", search.GetProperty("200").GetProperty("content")
            .GetProperty("application/json").GetProperty("schema").GetProperty("$ref").GetString());
        Assert.True(paths.GetProperty("/api/dashboard").GetProperty("get").GetProperty("security")[0].TryGetProperty("AdminSession", out _));
        var parameters = paths.GetProperty("/api/auth/login").GetProperty("post").GetProperty("parameters");
        Assert.Contains(parameters.EnumerateArray(), p => p.GetProperty("name").GetString() == "X-CSRF-Token");
    }

    [Fact]
    public async Task Invalid_credentials_and_missing_admin_role_cannot_open_workspace()
    {
        using var scope = fixture.App.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AdminUser>>();
        var user = new AdminUser { UserName = "reader@example.test", Email = "reader@example.test", DisplayName = "Reader" };
        Assert.True((await users.CreateAsync(user, fixture.Password)).Succeeded);
        using var client = Client();
        var wrong = await PostAsync(client, "/api/auth/login", new { email = DemoInitializer.Email, password = "incorrect" });
        var denied = await PostAsync(client, "/api/auth/login", new { email = user.Email, password = fixture.Password });
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/dashboard")).StatusCode);
    }

    [Fact]
    public async Task Database_enforces_unique_reference_client_fk_and_valid_status()
    {
        await using var db = new NpgsqlConnection(fixture.ScopedConnection);
        await db.OpenAsync();
        async Task Reject(string sql, string state)
        {
            await using var cmd = new NpgsqlCommand(sql, db);
            var error = await Assert.ThrowsAsync<PostgresException>(() => cmd.ExecuteNonQueryAsync());
            Assert.Equal(state, error.SqlState);
        }
        await Reject("""UPDATE "Matters" SET "Reference" = 'same'""", PostgresErrorCodes.UniqueViolation);
        await Reject("""UPDATE "Matters" SET "ClientId" = gen_random_uuid()""", PostgresErrorCodes.ForeignKeyViolation);
        await Reject("""UPDATE "Matters" SET "Status" = 'Unknown'""", PostgresErrorCodes.CheckViolation);
    }

    [Fact]
    public async Task Deadline_window_includes_today_and_excludes_day_seven_closed_and_past_matters()
    {
        using var scope = fixture.App.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<WorkspaceDb>();
        var today = DateOnly.FromDateTime(WorkspaceFixture.SeedDate.UtcDateTime).AddYears(1);
        var client = new Client("Window test");
        foreach (var (offset, status) in new[] { (-1, MatterStatus.Open), (0, MatterStatus.Open), (6, MatterStatus.InReview), (7, MatterStatus.Open), (1, MatterStatus.Closed) })
        {
            db.Matters.Add(new Matter(client, $"window-{offset}", "Window matter", "Property", "Test",
                status, MatterPriority.Normal, WorkspaceFixture.SeedDate, today.AddDays(offset)));
        }
        try
        {
            await db.SaveChangesAsync();
            var board = await new DashboardService(new DashboardReader(db), new FixedClock(today)).GetAsync(default);
            Assert.Equal(2, board.DueInSevenDays);
            Assert.Equal(new[] { today, today.AddDays(6), today.AddDays(7) }, board.UpcomingDeadlines.Select(m => m.Deadline!.Value));
        }
        finally
        {
            await db.Matters.Where(m => m.ClientId == client.Id).ExecuteDeleteAsync();
            await db.Clients.Where(c => c.Id == client.Id).ExecuteDeleteAsync();
        }
    }
}
