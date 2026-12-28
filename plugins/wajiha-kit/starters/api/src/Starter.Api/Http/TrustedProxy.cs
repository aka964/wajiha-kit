using Microsoft.AspNetCore.HttpOverrides;
using IPNetwork = System.Net.IPNetwork;

namespace Starter.Api.Http;

/// <summary>
/// The proxy in front of the API (nginx, a load balancer). <c>Proxy:Networks</c> lists where it calls from, like
/// <c>10.0.0.0/8</c>: only from there is <c>X-Forwarded-For</c> believed. Without it every visitor has the proxy's address and
/// shares one sign-in limit; believing it from anywhere would let a visitor invent an address for each guess.
/// </summary>
public static class TrustedProxy
{
    private const string Setting = "Proxy:Networks";

    public static void AddTrustedProxy(this IServiceCollection services, IConfiguration configuration)
    {
        var networks = NetworksOf(configuration).Select(Parse).ToArray();
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = networks.Length == 0
                ? ForwardedHeaders.None
                : ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.KnownProxies.Clear();
            options.KnownIPNetworks.Clear();
            foreach (var network in networks)
            {
                options.KnownIPNetworks.Add(network);
            }

            // Every address of the chain is checked against the networks, from the nearest: the first stranger is the visitor.
            options.ForwardLimit = null;
        });
    }

    public static void UseTrustedProxy(this WebApplication app)
    {
        app.UseForwardedHeaders();
        if (!app.Environment.IsDevelopment() && NetworksOf(app.Configuration).Length == 0)
        {
            Log.NoProxy(app.Logger);
        }
    }

    private static string[] NetworksOf(IConfiguration configuration) => configuration.GetSection(Setting).Get<string[]>() ?? [];

    private static IPNetwork Parse(string text) => IPNetwork.TryParse(text, out var network)
        ? network
        : throw new InvalidOperationException($"{Setting}: \"{text}\" is not a network like 10.0.0.0/8.");
}

internal static partial class Log
{
    [LoggerMessage(LogLevel.Warning, "Proxy:Networks is empty. Behind a proxy, all visitors now share one address and one sign-in limit.")]
    public static partial void NoProxy(ILogger logger);
}
