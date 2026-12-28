using Microsoft.Extensions.Options;
using Starter.Api.Http;
using Starter.Api.OpenApi;
using Starter.Application;
using Starter.Infrastructure;
using Starter.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApiHttp(builder.Configuration);
builder.Services.AddTrustedProxy(builder.Configuration);
builder.Services.AddApiDocument();

var app = builder.Build();

// A missing setting stops the start here, before anything touches the database.
app.Services.GetRequiredService<IStartupValidator>().Validate();

// "dotnet Starter.Api.dll migrate": the step of a deployment that runs once, before the new version starts.
if (args is ["migrate"])
{
    await app.Services.PrepareDatabaseAsync(migrate: true, app.Lifetime.ApplicationStopping);
    return;
}

app.UseTrustedProxy();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseApiLanguage();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealth();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi("/openapi/v1.json").AllowAnonymous();
}

await app.Services.PrepareDatabaseAsync(migrate: false, app.Lifetime.ApplicationStopping);
await app.RunAsync();
