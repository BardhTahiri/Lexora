using Lexora.Application.Interfaces;
using Lexora.Application.Service;
using Lexora.Domain.DTOs;
using Lexora.Domain.Matters;
using Xunit;

namespace Lexora.Tests;

public class ApplicationServiceTests
{
    [Theory]
    [InlineData("", "password")]
    [InlineData("invalid", "password")]
    [InlineData("admin@example.test", "")]
    public async Task Invalid_login_does_not_call_identity(string email, string password)
    {
        var identity = new FakeIdentity();
        var service = new AuthService(identity);
        Assert.Null(await service.SignInAsync(new LoginRequest { Email = email, Password = password }));
        Assert.Equal(0, identity.SignInCalls);
    }

    [Fact]
    public async Task Login_normalizes_email_and_requires_admin_without_changing_password()
    {
        var identity = new FakeIdentity();
        var service = new AuthService(identity);
        var result = await service.SignInAsync(new LoginRequest
        {
            Email = " admin@example.test ", Password = " keep spaces "
        });
        Assert.Same(identity.Profile, result);
        Assert.Equal("admin@example.test", identity.Email);
        Assert.Equal(" keep spaces ", identity.Password);
        Assert.Equal("Admin", identity.Role);
    }

    [Fact]
    public async Task Logout_validates_user_id_and_delegates_session_revocation()
    {
        var identity = new FakeIdentity();
        var service = new AuthService(identity);
        await Assert.ThrowsAsync<ArgumentException>(() => service.SignOutAsync(" "));
        Assert.Null(identity.SignedOutUser);
        await service.SignOutAsync("user-id");
        Assert.Equal("user-id", identity.SignedOutUser);
    }

    [Fact]
    public async Task Dashboard_uses_utc_day_and_passes_window_limits_and_cancellation_to_storage()
    {
        var store = new FakeDashboardStore();
        var service = new DashboardService(store, new FixedClock());
        using var cancellation = new CancellationTokenSource();
        Assert.Same(store.Result, await service.GetAsync(cancellation.Token));
        Assert.Equal(new DateOnly(2030, 6, 16), store.Query!.Today);
        Assert.Equal(new DateOnly(2030, 6, 23), store.Query.DueBefore);
        Assert.Equal(MatterStatus.Closed, store.Query.ExcludedStatus);
        Assert.Equal(6, store.Query.RecentLimit);
        Assert.Equal(4, store.Query.UpcomingLimit);
        Assert.Equal(cancellation.Token, store.CancellationToken);
    }

    private class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2030, 6, 17, 1, 0, 0, TimeSpan.FromHours(2));
    }

    private class FakeDashboardStore : IDashboardStore
    {
        public DashboardQuery? Query { get; private set; }
        public CancellationToken CancellationToken { get; private set; }
        public WorkspaceDashboard Result { get; } = new();
        public Task<WorkspaceDashboard> ReadAsync(DashboardQuery query, CancellationToken cancellationToken)
        {
            Query = query;
            CancellationToken = cancellationToken;
            return Task.FromResult(Result);
        }
    }

    private class FakeIdentity : IIdentitySession
    {
        public int SignInCalls { get; private set; }
        public string? Email { get; private set; }
        public string? Password { get; private set; }
        public string? Role { get; private set; }
        public string? SignedOutUser { get; private set; }
        public AdminProfile Profile { get; } = new() { DisplayName = "Admin", Email = "admin@example.test" };

        public Task<AdminProfile?> SignInAsync(string email, string password, string requiredRole)
        {
            SignInCalls++;
            Email = email;
            Password = password;
            Role = requiredRole;
            return Task.FromResult<AdminProfile?>(Profile);
        }

        public Task SignOutAsync(string userId)
        {
            SignedOutUser = userId;
            return Task.CompletedTask;
        }
    }
}
