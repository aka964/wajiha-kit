using Microsoft.Extensions.DependencyInjection;
using Starter.Application.Auth;
using Starter.Application.Suppliers;
using Starter.Application.Users;

namespace Starter.Application;

public static class DependencyInjection
{
    /// <summary>One line per use case.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services) => services
        .AddScoped<SignIn>()
        .AddScoped<RefreshSession>()
        .AddScoped<SignOut>()
        .AddScoped<ChangePassword>()
        .AddScoped<RenameSelf>()
        .AddScoped<UserManager>()
        .AddScoped<CreateUser>()
        .AddScoped<UpdateUser>()
        .AddScoped<ResetPassword>()
        .AddScoped<CreateSupplier>()
        .AddScoped<UpdateSupplier>()
        .AddScoped<DeleteSupplier>();
}
