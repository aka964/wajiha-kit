using Microsoft.Extensions.DependencyInjection;
using Starter.Application.Auth;
using Starter.Application.Suppliers;

namespace Starter.Application;

public static class DependencyInjection
{
    /// <summary>One line per use case.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services) => services
        .AddScoped<SignIn>()
        .AddScoped<RefreshSession>()
        .AddScoped<SignOut>()
        .AddScoped<ChangePassword>()
        .AddScoped<CreateSupplier>()
        .AddScoped<UpdateSupplier>()
        .AddScoped<DeleteSupplier>();
}
