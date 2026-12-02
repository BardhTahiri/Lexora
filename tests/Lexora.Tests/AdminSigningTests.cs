using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Lexora.Domain.DTOs;
using Lexora.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PdfSharp.Pdf.IO;
using Xunit;

namespace Lexora.Tests;

[Trait("Category", "Postgres")]
public class AdminSigningTests(WorkspaceFixture fixture) : IClassFixture<WorkspaceFixture>
{
    //test
    private HttpClient Client() => fixture.App.CreateClient(new WebApplicationFactoryClientOptions
        { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });

    private static async Task<HttpResponseMessage> Post(HttpClient client, string path, object? body = null)
    {
        var csrf = await client.GetFromJsonAsync<CsrfToken>("/api/auth/csrf");
        using var request = new HttpRequestMessage(HttpMethod.Post, path);
        request.Headers.Add("X-CSRF-Token", csrf!.Token);
        if (body is not null) request.Content = JsonContent.Create(body);
        return await client.SendAsync(request);
    }

    [Fact]
    public async Task Admin_signing_requires_consent_and_session_and_preserves_exact_original()
    {
        using var http = Client();
        var clients = "/api/clients";
        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync(clients)).StatusCode);
        (await Post(http, "/api/auth/login", new { email = DemoInitializer.Email, password = fixture.Password })).EnsureSuccessStatusCode();
        var client = (await http.GetFromJsonAsync<List<ClientDetails>>(clients))!.First();
        var opened = await Post(http, $"{clients}/{client.Id}/matters", new OpenMatterInput
            { Title = "Administrator signing test", Practice = "Property", Summary = "Fictional test matter" });
        opened.EnsureSuccessStatusCode();
        var matterId = await opened.Content.ReadFromJsonAsync<Guid>();
        var documents = $"/api/matters/{matterId}/documents";
        var original = DocumentTests.Pdf();
        using var upload = new HttpRequestMessage(HttpMethod.Post, documents);
        upload.Headers.Add("X-CSRF-Token", (await http.GetFromJsonAsync<CsrfToken>("/api/auth/csrf"))!.Token);
        upload.Content = new MultipartFormDataContent { { new ByteArrayContent(original), "file", "agreement.pdf" } };
        var uploaded = await http.SendAsync(upload);
        uploaded.EnsureSuccessStatusCode();
        var document = (await uploaded.Content.ReadFromJsonAsync<DocumentDetails>())!;
        var path = $"{documents}/{document.Id}/admin-signature";
        var requestPath = $"{documents}/{document.Id}/signature-requests";
        var valid = new { typedSignature = "Avery Morgan", consent = true };

        using var anonymous = Client();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Post(anonymous, path, valid)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await http.PostAsJsonAsync(path, valid)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Post(http, path, new { typedSignature = "Avery Morgan", consent = false })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Post(http, path, new { typedSignature = "Someone Else", consent = true })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Post(http,
            $"/api/matters/{Guid.NewGuid()}/documents/{document.Id}/admin-signature", valid)).StatusCode);

        (await Post(http, requestPath, new { signerName = "Jordan Example", email = "jordan@example.test" })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await Post(http, path, valid)).StatusCode);
        var invitation = Assert.Single((await http.GetFromJsonAsync<List<SignatureRequestDetails>>(requestPath))!);
        (await Post(http, requestPath + "/" + invitation.Id + "/revoke")).EnsureSuccessStatusCode();

        var attempts = await Task.WhenAll(Post(http, path, valid), Post(http, path, valid));
        Assert.Single(attempts, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Single(attempts, r => r.StatusCode == HttpStatusCode.Conflict);
        var details = (await http.GetFromJsonAsync<AdminSignatureDetails>(path))!;
        Assert.Equal(document.Id, details.DocumentId);
        Assert.Equal("Avery Morgan", details.SignerName);
        var download = await http.GetAsync(path + "/pdf");
        download.EnsureSuccessStatusCode();
        Assert.Equal("application/pdf", download.Content.Headers.ContentType!.MediaType);
        Assert.True(download.Headers.CacheControl!.NoStore);
        Assert.Contains("sandbox", download.Headers.GetValues("Content-Security-Policy").Single());
        var signedBytes = await download.Content.ReadAsByteArrayAsync();
        using (var stream = new MemoryStream(signedBytes))
        using (var pdf = PdfReader.Open(stream, PdfDocumentOpenMode.Import)) Assert.Equal(2, pdf.PageCount);
        Assert.Equal(original, await http.GetByteArrayAsync(documents + "/" + document.Id));

        using var scope = fixture.App.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<WorkspaceDb>();
        var record = await db.SignedRecords.AsNoTracking().SingleAsync(r => r.DocumentId == document.Id);
        var admin = await db.Users.AsNoTracking().SingleAsync(u => u.Email == DemoInitializer.Email);
        Assert.Equal(admin.Id, record.AdminUserId);
        Assert.Null(record.SignatureRequestId);
        Assert.Equal(Convert.ToHexString(SHA256.HashData(original)), record.OriginalSha256);
        Assert.Equal(Convert.ToHexString(SHA256.HashData(signedBytes)), record.SignedSha256);
        Assert.Equal("Avery Morgan", record.TypedSignature);
        Assert.Equal(HttpStatusCode.Conflict, (await Post(http, requestPath,
            new { signerName = "Jordan Example", email = "jordan@example.test" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(path + "/pdf")).StatusCode);

        var activityPath = $"/api/matters/{matterId}/activity";
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(activityPath)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await http.GetAsync(activityPath + "?page=0")).StatusCode);
        var activity = (await http.GetFromJsonAsync<MatterActivityPage>(activityPath))!;
        Assert.Equal("agreement.pdf", Assert.Single(activity.Items, item => item.Kind == "admin-signed").Label);
        Assert.Empty((await http.GetFromJsonAsync<MatterActivityPage>(activityPath + "?page=2"))!.Items);
        (await Post(http, $"/api/matters/{matterId}/archive")).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync(activityPath)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync(path + "/pdf")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Post(http, path, valid)).StatusCode);
    }
}
