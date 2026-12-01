using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Lexora.Domain.DTOs;
using Lexora.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Lexora.Tests;

[Trait("Category", "Postgres")]
public class UploadRequestTests(WorkspaceFixture fixture) : IClassFixture<WorkspaceFixture>
{
    [Fact]
    public async Task Link_is_one_time_scoped_and_revocable()
    {
        using var admin = fixture.App.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        using var client = fixture.App.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        using var scope = fixture.App.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<WorkspaceDb>();
        var matters = await db.Matters.AsNoTracking().Take(2).ToListAsync();
        var matter = matters[0].Id;
        var path = $"/api/matters/{matter}/upload-requests";
        const string upload = "/api/public/upload";

        async Task<HttpResponseMessage> Write(string route, object? body = null)
        {
            var csrf = await admin.GetFromJsonAsync<CsrfToken>("/api/auth/csrf");
            using var request = new HttpRequestMessage(HttpMethod.Post, route);
            request.Headers.Add("X-CSRF-Token", csrf!.Token);
            if (body is not null) request.Content = JsonContent.Create(body);
            return await admin.SendAsync(request);
        }
        async Task<string> Create()
        {
            using var response = await Write(path, new { label = "Fictional request" });
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            Assert.True(response.Headers.CacheControl!.NoStore);
            return (await response.Content.ReadFromJsonAsync<CreatedUploadRequest>())!.Token;
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(path)).StatusCode);
        (await Write("/api/auth/login", new { email = DemoInitializer.Email, password = fixture.Password })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(path, new { label = "No CSRF" })).StatusCode);
        var token = await Create();
        var hash = Convert.ToHexString(SHA256.HashData(Convert.FromHexString(token)));
        var stored = await db.UploadRequests.AsNoTracking().SingleAsync(r => r.TokenHash == hash);
        Assert.DoesNotContain(token, await admin.GetStringAsync(path), StringComparison.OrdinalIgnoreCase);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync("/api/public/signature/inspect", new { token })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync(upload + "/inspect", new { token })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Write($"/api/matters/{matters[1].Id}/upload-requests/{stored.Id}/revoke")).StatusCode);
        var bytes = DocumentTests.Pdf();
        async Task<HttpResponseMessage> Submit()
        {
            using var content = new MultipartFormDataContent
                { { new StringContent(token), "token" }, { new ByteArrayContent(bytes), "file", "client.pdf" } };
            return await client.PostAsync(upload, content);
        }
        var results = await Task.WhenAll(Submit(), Submit());
        Assert.Single(results, response => response.StatusCode == HttpStatusCode.NoContent);
        Assert.Single(results, response => response.StatusCode == HttpStatusCode.NotFound);
        var row = Assert.Single((await admin.GetFromJsonAsync<UploadRequestPage>(path))!.Items);
        Assert.Equal("Submitted", row.Status);
        var documentPath = $"/api/matters/{matter}/documents/{row.DocumentId}";
        Assert.Equal(bytes, await admin.GetByteArrayAsync(documentPath));
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(documentPath)).StatusCode);

        var revokedToken = await Create();
        var requests = (await admin.GetFromJsonAsync<UploadRequestPage>(path))!.Items;
        var pending = Assert.Single(requests, r => r.Status == "Awaiting upload");
        (await Write($"{path}/{pending.Id}/revoke")).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync(upload + "/inspect", new { token = revokedToken })).StatusCode);

        var expiredToken = await Create();
        var expiredHash = Convert.ToHexString(SHA256.HashData(Convert.FromHexString(expiredToken)));
        await db.UploadRequests.Where(r => r.TokenHash == expiredHash).ExecuteUpdateAsync(set => set
            .SetProperty(r => r.CreatedAt, WorkspaceFixture.SeedDate.AddDays(-8))
            .SetProperty(r => r.ExpiresAt, WorkspaceFixture.SeedDate.AddDays(-1)));
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync(upload + "/inspect", new { token = expiredToken })).StatusCode);
    }
}
