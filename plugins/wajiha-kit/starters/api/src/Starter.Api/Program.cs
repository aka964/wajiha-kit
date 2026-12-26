using Starter.Api.Http;
using Starter.Api.OpenApi;
using Starter.Application;
using Starter.Infrastructure;
using Starter.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApiHttp(builder.Configuration);
builder.Services.AddApiDocument();

var app = builder.Build();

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

await app.Services.PrepareDatabaseAsync(app.Lifetime.ApplicationStopping);
await app.RunAsync();
