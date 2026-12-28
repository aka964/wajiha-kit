using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.AspNetCore.RateLimiting;
using Starter.Api.Auth;
using Starter.Application.Auth;
using Starter.Application.Common;
using Starter.Infrastructure.Auth;

namespace Starter.Api.Http;

public static class HttpSetup
{
    /// <summary>The rate limit of the endpoints someone could guess against.</summary>
    public const string GuessableLimit = "guessable";

    private const long MaxBodyBytes = 1024 * 1024;

    private static readonly CultureInfo[] Languages = [new("ar"), new("en")];

    public static IServiceCollection AddApiHttp(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpContextAccessor();
        services.AddSingleton<ICaller, HttpCaller>();
        services.AddLocalization();
        services.AddProblemDetails(options => options.CustomizeProblemDetails = ApiProblems.Complete);
        services.AddExceptionHandler<ApiExceptionHandler>();
        services.Configure<Microsoft.AspNetCore.Server.Kestrel.Core.KestrelServerOptions>(
            kestrel => kestrel.Limits.MaxRequestBodySize = MaxBodyBytes);

        services
            .AddControllers(options =>
            {
                // Field names in "errors" are the names on the wire.
                options.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider());
                options.ModelMetadataDetailsProviders.Add(new ValidationMessages());
                ValidationMessages.ApplyTo(options.ModelBindingMessageProvider);
            })
            .ConfigureApiBehaviorOptions(options => options.InvalidModelStateResponseFactory = ApiProblems.InvalidModel)
            .AddDataAnnotationsLocalization(options =>
                options.DataAnnotationLocalizerProvider = (_, factory) => factory.Create(typeof(Messages)))
            .AddJsonOptions(options => ConfigureJson(options.JsonSerializerOptions));
        // The OpenAPI document and the problem details read these options, not the controllers' ones.
        services.ConfigureHttpJsonOptions(options => ConfigureJson(options.SerializerOptions));

        // Closed by default: an endpoint that declares nothing needs a signed-in user.
        var authorization = services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
        foreach (var permission in Permissions.All)
        {
            authorization.AddPolicy(permission, policy => policy
                .RequireAuthenticatedUser()
                .RequireClaim(TokenClaims.Permissions, permission));
        }

        services.AddCors(options => options.AddDefaultPolicy(policy => policy
            .WithOrigins(configuration.GetSection("Cors:Origins").Get<string[]>() ?? [])
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()
            .WithExposedHeaders(CorrelationIdMiddleware.Header, "ETag", "Location", "Content-Disposition", "Retry-After")));

        var guessesPerMinute = configuration.GetValue("RateLimit:GuessesPerMinute", 20);
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = (context, _) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var wait))
                {
                    context.HttpContext.Response.Headers.RetryAfter =
                        Math.Ceiling(wait.TotalSeconds).ToString(CultureInfo.InvariantCulture);
                }

                return ValueTask.CompletedTask;
            };
            // Per client address: behind a proxy that takes Proxy:Networks (TrustedProxy).
            options.AddPolicy(GuessableLimit, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = guessesPerMinute, Window = TimeSpan.FromMinutes(1) }));
        });
        return services;
    }

    /// <summary>Numbers are numbers, never text, and an enum travels by name.</summary>
    private static void ConfigureJson(JsonSerializerOptions options)
    {
        options.NumberHandling = JsonNumberHandling.Strict;
        options.Converters.Add(new JsonStringEnumConverter());
    }

    /// <summary>
    /// The language of messages follows <c>Accept-Language</c>. Only the language: dates and numbers are parsed and
    /// written the same way for everyone.
    /// </summary>
    public static IApplicationBuilder UseApiLanguage(this IApplicationBuilder app)
    {
        var options = new RequestLocalizationOptions
        {
            DefaultRequestCulture = new RequestCulture(CultureInfo.InvariantCulture, Languages[1]),
            SupportedCultures = [CultureInfo.InvariantCulture],
            SupportedUICultures = Languages,
            ApplyCurrentCultureToResponseHeaders = true,
        };
        options.RequestCultureProviders = [new AcceptLanguageHeaderRequestCultureProvider { Options = options }];
        return app.UseRequestLocalization(options);
    }

    /// <summary><c>/health/live</c>: the process runs. <c>/health/ready</c>: it can also reach its database.</summary>
    public static void MapHealth(this WebApplication app)
    {
        app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
        app.MapHealthChecks("/health/ready").AllowAnonymous();
    }
}
