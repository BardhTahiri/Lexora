using Lexora.Infrastructure.Hosting;

if (args is ["--probe"])
{
    using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(4) };
    using var result = await client.GetAsync("http://127.0.0.1:8080/health/ready");
    return result.IsSuccessStatusCode ? 0 : 1;
}

var initialize = args is ["--initialize"];
var builder = WebApplication.CreateBuilder(initialize ? [] : args);
builder.AddWorkspace(typeof(Program).Assembly);

var app = builder.Build();
if (initialize)
{
    await app.InitializeWorkspaceAsync();
    return 0;
}

app.UseWorkspace();
await app.RunAsync();
return 0;

public partial class Program { }
