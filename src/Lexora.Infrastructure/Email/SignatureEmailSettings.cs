using System.Net.Mail;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace Lexora.Infrastructure.Email;

public class SignatureEmailSettings
{
    public required Uri PublicOrigin { get; init; }
    public required string Host { get; init; }
    public required MailAddress From { get; init; }
    public int Port { get; init; }
    public bool StartTls { get; init; }
    public string? Username { get; init; }
    public string? Password { get; init; }
    public string? SendcorexApiKey { get; init; }

    public static SignatureEmailSettings Read(IConfiguration config, IHostEnvironment environment)
    {
        var section = config.GetSection("SignatureEmail");
        var host = section["Host"];
        var port = section.GetValue<int>("Port", 587);
        var tls = section.GetValue<bool>("StartTls", true);
        var username = section["Username"];
        var password = section["Password"];
        var provider = section["Provider"]?.Trim().ToLowerInvariant() ?? "smtp";
        var apiKey = config["SENDCOREX_API_KEY"]?.Trim();
        if (!Uri.TryCreate(section["PublicOrigin"], UriKind.Absolute, out var origin) ||
            origin.PathAndQuery != "/" || origin.Fragment.Length != 0 || origin.UserInfo.Length != 0 ||
            (origin.Scheme != "https" && !(environment.IsDevelopment() && origin.IsLoopback && origin.Scheme == "http")) ||
            !MailAddress.TryCreate(section["From"], out var from))
            throw new InvalidOperationException("Invalid SignatureEmail public origin or sender address.");

        if (provider == "sendcorex")
        {
            if (string.IsNullOrWhiteSpace(apiKey) || apiKey.Any(c => char.IsWhiteSpace(c) || char.IsControl(c)))
                throw new InvalidOperationException("Set SENDCOREX_API_KEY to a valid Sendcorex API key.");
            return new SignatureEmailSettings { PublicOrigin = origin, From = from, Host = "", SendcorexApiKey = apiKey };
        }

        if (provider != "smtp" || string.IsNullOrWhiteSpace(host) || port is < 1 or > 65535 ||
            (string.IsNullOrEmpty(username) != string.IsNullOrEmpty(password)) ||
            (!tls && (!environment.IsDevelopment() || !string.IsNullOrEmpty(username))))
            throw new InvalidOperationException("Invalid SignatureEmail provider or SMTP settings.");

        return new SignatureEmailSettings { PublicOrigin = origin, Host = host, Port = port, From = from,
            StartTls = tls, Username = username, Password = password };
    }
}
