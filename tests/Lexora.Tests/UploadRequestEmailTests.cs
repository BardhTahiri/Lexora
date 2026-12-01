using System.Net.Mail;
using Lexora.Application.Interfaces;
using Lexora.Application.Service;
using Lexora.Domain.ApiResponse;
using Lexora.Domain.DTOs;
using Lexora.Infrastructure.Email;
using Lexora.Infrastructure.Persistence;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Lexora.Tests;

[Trait("Category", "Postgres")]
public class UploadRequestEmailTests(WorkspaceFixture fixture) : IClassFixture<WorkspaceFixture>
{
    private sealed class TestClock : TimeProvider
    {
        public DateTimeOffset Now = WorkspaceFixture.SeedDate.AddHours(1);
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class Mailbox : ISignatureMailer
    {
        public List<string> Messages { get; } = [];
        public bool Fails { get; set; }

        public Task SendAsync(string recipient, string body, CancellationToken ct)
        {
            Assert.Equal("client@example.test", recipient);
            if (Fails) throw new SmtpException("Test mail failure");
            Messages.Add(body);
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task Delivery_retries_then_sends_one_reminder_and_clears_the_token()
    {
        using var scope = fixture.App.Services.CreateScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<WorkspaceDb>();
        var clock = new TestClock();
        var mail = new Mailbox { Fails = true };
        var settings = new SignatureEmailSettings
        {
            PublicOrigin = new Uri("https://lexora.example.test"), Host = "smtp.example.test",
            From = new MailAddress("lexora@example.test")
        };
        var store = services.GetRequiredService<IUploadRequestStore>();
        var service = new UploadRequestService(store, services.GetRequiredService<IPdfValidator>(), clock, true);
        var matterId = await db.Matters.Select(m => m.Id).FirstAsync();
        var result = Assert.IsType<SuccessfulResponse>(await service.CreateAsync(matterId, "Lease", "client@example.test", default));
        var token = Assert.IsType<CreatedUploadRequest>(result.Data).Token;

        async Task<bool> Deliver()
        {
            using var worker = fixture.App.Services.CreateScope();
            return await new UploadRequestEmailDelivery(worker.ServiceProvider.GetRequiredService<WorkspaceDb>(),
                services.GetRequiredService<IDataProtectionProvider>(), settings, mail, clock,
                NullLogger<UploadRequestEmailDelivery>.Instance).DeliverNextAsync(default);
        }

        var row = await db.UploadRequests.AsNoTracking().SingleAsync();
        Assert.NotEqual(token, row.EncryptedEmailToken);
        Assert.True(await Deliver());
        Assert.Empty(mail.Messages);
        Assert.False(await Deliver());
        clock.Now = clock.Now.AddMinutes(1);
        mail.Fails = false;
        Assert.True(await Deliver());
        Assert.Contains("https://lexora.example.test/upload#" + token, Assert.Single(mail.Messages));
        Assert.False(await Deliver());
        clock.Now = clock.Now.AddDays(3);
        Assert.True(await Deliver());
        Assert.Equal(2, mail.Messages.Count);
        Assert.Contains("still waiting", mail.Messages[1]);
        Assert.False(await Deliver());
        row = await db.UploadRequests.AsNoTracking().SingleAsync();
        Assert.NotNull(row.EmailSentAt);
        Assert.NotNull(row.ReminderSentAt);
        Assert.Null(row.EncryptedEmailToken);

        await service.CreateAsync(matterId, "Canceled", "client@example.test", default);
        var canceled = await db.UploadRequests.AsNoTracking().SingleAsync(r => r.Label == "Canceled");
        await service.RevokeAsync(matterId, canceled.Id, default);
        Assert.False(await Deliver());
        Assert.Equal(2, mail.Messages.Count);
        Assert.Null(await db.UploadRequests.Where(r => r.Id == canceled.Id).Select(r => r.EncryptedEmailToken).SingleAsync());
    }
}
