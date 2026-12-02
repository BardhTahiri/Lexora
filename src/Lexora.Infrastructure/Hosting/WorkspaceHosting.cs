using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Lexora.Infrastructure.OpenApi;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Lexora.Application.Service;
using Lexora.Application.Interfaces;
using Lexora.Infrastructure.Authentication;
using Lexora.Infrastructure.Dashboard;
using Lexora.Infrastructure.Email;
using Lexora.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using Npgsql;
namespace Lexora.Infrastructure.Hosting;

// Hosting configuration has no use-case logic. Program calls these three setup methods.
public static class WorkspaceHosting
{
    public static void AddWorkspace(this WebApplicationBuilder builder, System.Reflection.Assembly controllerAssembly)
    {
        var config = builder.Configuration;
        var localHttp = builder.Environment.IsDevelopment() && config.GetValue<bool>("LocalHttp");
        var cookieSecurity = localHttp ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        var connection = new NpgsqlConnectionStringBuilder(config.GetConnectionString("Workspace") ?? "Host=localhost;Database=lexora");
        if (config["DatabasePassword"] is { Length: > 0 } dbPassword) connection.Password = dbPassword;
        builder.Services.AddDbContext<WorkspaceDb>(options => options.UseNpgsql(connection.ConnectionString));
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddScoped<IWorkspaceHealth, WorkspaceHealth>();
        builder.Services.AddScoped<IDashboardStore, DashboardReader>();
        builder.Services.AddScoped<IClientService, ClientService>();
        builder.Services.AddScoped<IClientStore, ClientStore>();
        builder.Services.AddScoped<IMatterService, MatterService>();
        builder.Services.AddScoped<IMatterStore, MatterStore>();
        builder.Services.AddScoped<IMatterTaskService, MatterTaskService>();
        builder.Services.AddScoped<IMatterTaskStore, MatterTaskStore>();
        builder.Services.AddScoped<IMatterNoteService, MatterNoteService>();
        builder.Services.AddScoped<IMatterNoteStore, MatterNoteStore>();
        builder.Services.AddScoped<IDocumentStore, DocumentStore>();
        builder.Services.AddScoped<IDocumentService, DocumentService>();
        builder.Services.AddScoped<IUploadRequestStore, UploadRequestStore>();
        builder.Services.AddScoped<IAdminNotificationStore, AdminNotificationStore>();
        builder.Services.AddScoped<IMatterActivityStore, MatterActivityStore>();
        builder.Services.AddScoped<MatterActivityService>();
        builder.Services.AddScoped<AdminNotificationService>();
        var emailEnabled = config.GetValue<bool>("SignatureEmail:Enabled");
        builder.Services.AddScoped(s => new UploadRequestService(s.GetRequiredService<IUploadRequestStore>(),
            s.GetRequiredService<IPdfValidator>(), s.GetRequiredService<TimeProvider>(), emailEnabled));
        builder.Services.AddScoped<ISignatureRequestService, SignatureRequestService>();
        builder.Services.AddScoped<ISignatureRequestStore, SignatureRequestStore>();
        builder.Services.AddScoped<IAdminSignatureService, AdminSignatureService>();
        builder.Services.AddScoped<IAdminSignatureStore, AdminSignatureStore>();
        builder.Services.AddScoped<IPublicSignatureService, PublicSignatureService>();
        builder.Services.AddScoped<IPublicSignatureStore, PublicSignatureStore>();
        builder.Services.AddSingleton<ISignedPdfBuilder, SignedPdfBuilder>();
        if (emailEnabled)
        {
            var mailSettings = SignatureEmailSettings.Read(config, builder.Environment);
            builder.Services.AddSingleton(mailSettings);
            if (mailSettings.SendcorexApiKey is not null)
                builder.Services.AddHttpClient<ISignatureMailer, SendcorexMailer>()
                    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false })
                    .RemoveAllLoggers();
            else
                builder.Services.AddSingleton<ISignatureMailer, SmtpSignatureMailer>();
            builder.Services.AddScoped<SignatureEmailDelivery>();
            builder.Services.AddScoped<UploadRequestEmailDelivery>();
            builder.Services.AddHostedService<SignatureEmailWorker>();
        }
        builder.Services.AddSingleton<IPdfValidator, PdfValidator>();
        builder.Services.AddScoped<IDashboardService, DashboardService>();
        builder.Services.AddScoped<IAuthService, AuthService>();
        builder.Services.AddScoped<IIdentitySession, AdminSession>();
        builder.Services.AddIdentity<AdminUser, IdentityRole<Guid>>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.Password.RequiredLength = 12;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        })
            .AddEntityFrameworkStores<WorkspaceDb>()
            .AddClaimsPrincipalFactory<AdminClaimsFactory>();
        builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.Zero);
        builder.Services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = "Lexora.Session";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.SecurePolicy = cookieSecurity;
            options.ExpireTimeSpan = TimeSpan.FromHours(4);
            options.SlidingExpiration = false;
            options.Events.OnValidatePrincipal = async ctx =>
            {
                await SecurityStampValidator.ValidatePrincipalAsync(ctx);
                // Stamp validation refreshes claims. Keep the original four-hour expiry.
                ctx.ShouldRenew = false;
            };
            options.Events.OnRedirectToLogin = ctx => { ctx.Response.StatusCode = 401; return Task.CompletedTask; };
            options.Events.OnRedirectToAccessDenied = ctx => { ctx.Response.StatusCode = 403; return Task.CompletedTask; };
        });
        builder.Services.AddAuthorization(options => options.FallbackPolicy =
            new AuthorizationPolicyBuilder().RequireAuthenticatedUser().RequireRole("Admin").Build());
        builder.Services.AddAntiforgery(options =>
        {
            options.HeaderName = "X-CSRF-Token";
            options.Cookie.Name = "Lexora.Csrf";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.SecurePolicy = cookieSecurity;
        });
        var protection = builder.Services.AddDataProtection().SetApplicationName("Lexora");
        if (config["KeyDirectory"] is { Length: > 0 } keyDirectory)
            protection.PersistKeysToFileSystem(new DirectoryInfo(keyDirectory));
        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy("login", ctx => RateLimitPartition.GetFixedWindowLimiter(
                ctx.Connection.RemoteIpAddress?.ToString() ?? "local", _ => new FixedWindowRateLimiterOptions
                { PermitLimit = 12, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
            options.AddPolicy("public-link", ctx => RateLimitPartition.GetFixedWindowLimiter(
                ctx.Connection.RemoteIpAddress?.ToString() ?? "local", _ => new FixedWindowRateLimiterOptions
                { PermitLimit = 30, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
        });
        builder.Services.AddProblemDetails();
        // The built-in MVC antiforgery authorization filter is registered by ViewFeatures.
        builder.Services.AddControllersWithViews(o =>
        {
            o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
            o.Conventions.Add(new ResponseConvention());
        })
            .AddApplicationPart(controllerAssembly)
            .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));
        builder.Services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo { Title = "Lexora workspace API", Version = "v1" });
            options.AddSecurityDefinition("AdminSession", new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.ApiKey,
                In = ParameterLocation.Cookie,
                Name = "Lexora.Session",
                Description = "HttpOnly session cookie set by POST /api/auth/login."
            });
            options.OperationFilter<SessionOperationFilter>();
        });
    }

    public static async Task InitializeWorkspaceAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<WorkspaceDb>();
        await db.Database.MigrateAsync();
        if (app.Configuration.GetValue<bool>("GrantRuntimeAccess"))
        {
            await db.Database.ExecuteSqlRawAsync("""
            GRANT SELECT ON "Clients", "Matters", "AspNetUsers", "AspNetRoles", "AspNetUserRoles",
                "AspNetUserClaims", "AspNetRoleClaims" TO lexora_app;
            GRANT UPDATE ON "AspNetUsers" TO lexora_app;
            GRANT INSERT ("Id", "Name"), UPDATE ("Name") ON "Clients" TO lexora_app;
            GRANT INSERT ON "Matters" TO lexora_app;
            GRANT SELECT, INSERT ON "MatterTasks" TO lexora_app;
            GRANT SELECT, INSERT ON "MatterNotes" TO lexora_app;
            GRANT SELECT, INSERT ON "Documents" TO lexora_app;
            GRANT SELECT, INSERT ON "UploadRequests" TO lexora_app;
            GRANT SELECT, INSERT ON "AdminNotifications" TO lexora_app;
            GRANT SELECT, INSERT ON "MatterActivities" TO lexora_app;
            GRANT UPDATE ("ReadAt") ON "AdminNotifications" TO lexora_app;
            GRANT UPDATE ("RevokedAt", "DocumentId", "ReviewedAt", "CorrectionRequested") ON "UploadRequests" TO lexora_app;
            GRANT UPDATE ("EncryptedEmailToken", "NextEmailAt", "EmailSentAt", "ReminderSentAt", "EmailFailedAt", "EmailAttempts") ON "UploadRequests" TO lexora_app;
            GRANT SELECT, INSERT ON "SignatureRequests" TO lexora_app;
            GRANT SELECT, INSERT, DELETE ON "EmailOutbox" TO lexora_app;
            GRANT UPDATE ("Attempts", "NextAttemptAt") ON "EmailOutbox" TO lexora_app;
            GRANT UPDATE ("RevokedAt", "SentAt", "ViewedAt", "StartedAt", "SignedAt", "DeliveryFailedAt") ON "SignatureRequests" TO lexora_app;
            GRANT SELECT, INSERT ON "SignedRecords" TO lexora_app;
            GRANT UPDATE ("Name") ON "Documents" TO lexora_app;
            GRANT UPDATE ("CompletedAt") ON "MatterTasks" TO lexora_app;
            GRANT UPDATE ("ArchivedAt") ON "Matters" TO lexora_app;
            GRANT UPDATE ("Title", "Practice", "Summary", "Status", "Priority", "Deadline") ON "Matters" TO lexora_app;
            """);
        }
        if (app.Configuration.GetValue<bool>("SeedDemo"))
        {
            var password = app.Configuration["DemoAdminPassword"];
            if (string.IsNullOrWhiteSpace(password)) throw new InvalidOperationException("DemoAdminPassword is required for demo setup.");
            await DemoInitializer.SeedAsync(db, services.GetRequiredService<UserManager<AdminUser>>(),
                services.GetRequiredService<RoleManager<IdentityRole<Guid>>>(), password, TimeProvider.System.GetUtcNow());
        }
    }

    public static void UseWorkspace(this WebApplication app)
    {
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        if (!app.Environment.IsDevelopment()) { app.UseHsts(); app.UseHttpsRedirection(); }
        app.Use(async (ctx, next) =>
        {
            ctx.Response.Headers.XContentTypeOptions = "nosniff";
            ctx.Response.Headers["Referrer-Policy"] = "no-referrer";
            ctx.Response.Headers["X-Frame-Options"] = "DENY";
            ctx.Response.Headers["Content-Security-Policy"] = ctx.Request.Path.StartsWithSegments("/swagger") && app.Environment.IsDevelopment()
                ? "default-src 'self'; script-src 'self' 'unsafe-inline'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; frame-ancestors 'none'"
                : "default-src 'self'; object-src 'none'; frame-ancestors 'none'; base-uri 'none'; form-action 'self'; img-src 'self' data:";
            await next();
        });
        if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }
        app.UseDefaultFiles();
        app.UseStaticFiles();
        app.UseRouting();
        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        app.MapFallback("/api/{**path}", () => Results.NotFound()).AllowAnonymous();
        app.MapFallbackToFile("index.html").AllowAnonymous();

    }
}
