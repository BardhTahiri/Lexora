using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Lexora.Domain.DTOs;
using Lexora.Domain.Matters;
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
        var matters = await db.Matters.AsNoTracking().Where(m => m.Status != MatterStatus.Closed).Take(2).ToListAsync();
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
        async Task<PendingActionGroup> Pending(string kind) => Assert.Single(
            (await admin.GetFromJsonAsync<WorkspaceDashboard>("/api/dashboard", WorkspaceFixture.ApiJson))!.PendingActions, group => group.Kind == kind);

        Assert.Equal(1, (await Pending("upload")).Count);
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
        Assert.Equal(0, (await Pending("upload")).Count);
        Assert.Equal(row.Id, Assert.Single((await Pending("review")).Items).Id);
        const string inbox = "/api/notifications";
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(inbox)).StatusCode);
        var feed = (await admin.GetFromJsonAsync<AdminNotificationPage>(inbox))!;
        var notice = Assert.Single(feed.Items);
        Assert.Equal(1, feed.UnreadCount);
        Assert.Equal(matter, notice.MatterId);
        Assert.Equal("client-uploaded", notice.Kind);
        var readPath = $"{inbox}/{notice.Id}/read";
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync(readPath, null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Write(readPath)).StatusCode);
        var afterRead = (await admin.GetFromJsonAsync<AdminNotificationPage>($"{inbox}?matterId={matter}"))!;
        Assert.Equal(0, afterRead.UnreadCount);
        Assert.Equal(1, (await Pending("review")).Count);
        Assert.NotNull(Assert.Single(afterRead.Items).ReadAt);
        Assert.Equal("Submitted", Assert.Single((await admin.GetFromJsonAsync<UploadRequestPage>(path))!.Items).Status);
        var documentPath = $"/api/matters/{matter}/documents/{row.DocumentId}";
        Assert.Equal(bytes, await admin.GetByteArrayAsync(documentPath));
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(documentPath)).StatusCode);

        var reviewPath = $"{path}/{row.Id}/review";
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(reviewPath, new { decision = "accept" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Write(reviewPath, new { decision = "correct", instructions = " " })).StatusCode);
        var decisions = await Task.WhenAll(
            Write(reviewPath, new { decision = "correct", instructions = "Include the final page." }),
            Write(reviewPath, new { decision = "correct", instructions = "Include the final page." }));
        var corrected = Assert.Single(decisions, response => response.StatusCode == HttpStatusCode.Created);
        Assert.Single(decisions, response => response.StatusCode == HttpStatusCode.Conflict);
        var correctionToken = (await corrected.Content.ReadFromJsonAsync<CreatedUploadRequest>())!.Token;
        var correctionPreview = await client.PostAsJsonAsync(upload + "/inspect", new { token = correctionToken });
        Assert.Equal("Include the final page.", (await correctionPreview.Content.ReadFromJsonAsync<UploadRequestPreview>())!.CorrectionInstructions);
        var history = (await admin.GetFromJsonAsync<UploadRequestPage>(path))!.Items;
        Assert.Equal("Correction requested", Assert.Single(history, item => item.Id == row.Id).Status);
        var replacement = Assert.Single(history, item => item.CorrectsRequestId == row.Id);
        var replacementReview = $"{path}/{replacement.Id}/review";
        Assert.Equal(HttpStatusCode.Conflict, (await Write(replacementReview, new { decision = "accept" })).StatusCode);
        using var replacementFile = new MultipartFormDataContent
            { { new StringContent(correctionToken), "token" }, { new ByteArrayContent(DocumentTests.Pdf(2)), "file", "replacement.pdf" } };
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync(upload, replacementFile)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Write(replacementReview, new { decision = "accept" })).StatusCode);
        history = (await admin.GetFromJsonAsync<UploadRequestPage>(path))!.Items;
        var accepted = Assert.Single(history, item => item.Status == "Accepted");
        Assert.NotNull(accepted.ReviewedAt);
        Assert.NotEqual(row.DocumentId, accepted.DocumentId);
        var activity = (await admin.GetFromJsonAsync<MatterActivityPage>($"/api/matters/{matter}/activity"))!;
        Assert.Single(activity.Items, item => item.Kind == "correction-requested");
        Assert.Single(activity.Items, item => item.Kind == "submission-accepted");
        Assert.Equal(2, activity.Items.Count(item => item.Kind == "client-uploaded"));
        Assert.Empty((await admin.GetFromJsonAsync<MatterActivityPage>($"/api/matters/{matters[1].Id}/activity"))!.Items);
        Assert.Equal(bytes, await admin.GetByteArrayAsync(documentPath));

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
        Assert.Equal(0, (await Pending("upload")).Count);
        Assert.Equal(0, (await Pending("review")).Count);
    }
}
