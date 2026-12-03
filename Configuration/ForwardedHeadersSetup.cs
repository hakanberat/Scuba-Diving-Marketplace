using System.Net;
using Microsoft.AspNetCore.HttpOverrides;

namespace DiveMarketplace.Configuration;

public static class ForwardedHeadersSetup
{
    public static ForwardedHeadersOptions Create(IConfiguration configuration, IHostEnvironment environment)
    {
        var options = new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
            ForwardLimit = 1
        };
        var enabled = configuration.GetValue<bool>("ForwardedHeaders:Enabled");
        if (!enabled)
        {
            options.ForwardedHeaders = ForwardedHeaders.None;
            return options;
        }

        var proxies = configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? [];
        if (environment.IsProduction() && proxies.Length == 0)
            throw new InvalidOperationException("Production forwarded headers require at least one KnownProxies entry.");
        foreach (var value in proxies)
        {
            if (!IPAddress.TryParse(value, out var address))
                throw new InvalidOperationException($"Invalid ForwardedHeaders:KnownProxies value: {value}");
            options.KnownProxies.Add(address);
        }
        return options;
    }
}
