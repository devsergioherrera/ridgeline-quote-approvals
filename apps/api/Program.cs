using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication;
using Ridgeline.Api;
using Ridgeline.Api.Auth;
using Ridgeline.Api.Endpoints;
using Ridgeline.Api.Errors;
using Ridgeline.Api.OpenApi;
using Ridgeline.Api.Workers;
using Ridgeline.Application.Ports;
using Ridgeline.Integrations;
using Ridgeline.Integrations.Time;
using Ridgeline.Persistence;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

string connectionString = builder.Configuration.GetConnectionString("Ridgeline")
    ?? throw new InvalidOperationException("Connection string 'Ridgeline' is missing.");
builder.Services.AddPersistence(connectionString);
builder.Services.AddIntegrations(builder.Configuration);
builder.Services.AddApplication();

builder.Services.AddSingleton(builder.Configuration.GetRequiredSection("QuoteChecks").Get<QuoteCheckOptions>()
    ?? throw new InvalidOperationException("Configuration section 'QuoteChecks' is empty."));
builder.Services.AddSingleton<CheckSignal>();
builder.Services.AddSingleton<ICheckSignal>(services => services.GetRequiredService<CheckSignal>());
builder.Services.AddHostedService<QuoteCheckWorker>();

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
    options.SerializerOptions.RespectNullableAnnotations = true;
    options.SerializerOptions.RespectRequiredConstructorParameters = true;
    // Plain enum names: query strings cannot parse snake_case values, and both must match.
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddOpenApi(options => options.AddDocumentTransformer<UserIdSecurityTransformer>());
builder.Services
    .AddAuthentication(UserIdAuthenticationHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, UserIdAuthenticationHandler>(UserIdAuthenticationHandler.SchemeName, null);
builder.Services.AddAuthorization();

WebApplication app = builder.Build();
await app.PrepareDatabaseAsync();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();

app.MapOpenApi();
app.UseSwaggerUI(options =>
{
    options.DocumentTitle = "Ridgeline Quote Approvals";
    options.SwaggerEndpoint("/openapi/v1.json", "Ridgeline Quote Approvals");
    options.EnablePersistAuthorization();
});
app.MapGet("/health", () => TypedResults.Ok()).ExcludeFromDescription();

RouteGroupBuilder api = app.MapGroup(string.Empty).RequireAuthorization();
api.MapDraftEndpoints();
api.MapQuoteEndpoints();
api.MapRuleEndpoints();
api.MapAuditEndpoints();
api.MapOperationEndpoints(app.Services.GetRequiredService<PolicyClockOptions>());

app.Run();
