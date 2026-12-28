using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Starter.Application.Auth;
using Starter.Application.Changes;
using Starter.Application.Common;
using Starter.Application.Notifications;
using Starter.Application.Overview;
using Starter.Application.Search;
using Starter.Application.Suppliers;
using Starter.Application.Users;
using Starter.Infrastructure.Auth;
using Starter.Infrastructure.Persistence;

namespace Starter.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<TimeProvider>(new ZonedClock(ZonedClock.ZoneOf(configuration[ZonedClock.Setting])));
        services.AddDbContext<AppDbContext>(options => options
            .UseNpgsql(configuration.GetConnectionString("Default"))
            .UseSnakeCaseNamingConvention());
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<AppDbContext>());
        services.AddScoped<ISupplierRepository, SupplierRepository>();
        services.AddScoped<ISupplierQueries, SupplierQueries>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IUserQueries, UserQueries>();
        services.AddScoped<IDirectoryQueries, DirectoryQueries>();
        services.AddScoped<IChangeQueries, ChangeQueries>();
        services.AddScoped<IOverviewQueries, OverviewQueries>();
        services.AddScoped<ISearchQueries, SearchQueries>();
        services.AddScoped<INotifier, NotificationStore>();
        services.AddScoped<INotificationStore, NotificationStore>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");

        services.AddOptions<AuthOptions>()
            .Bind(configuration.GetSection(AuthOptions.Section))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<ITokenIssuer, TokenIssuer>();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<AuthOptions>>((bearer, auth) =>
            {
                bearer.MapInboundClaims = false;
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = auth.Value.Issuer,
                    ValidAudience = auth.Value.Audience,
                    IssuerSigningKey = TokenIssuer.KeyOf(auth.Value),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = TokenClaims.UserId,
                    RoleClaimType = TokenClaims.Roles,
                };
            });
        return services;
    }
}
