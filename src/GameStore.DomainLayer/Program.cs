// Domain Layer (startup): configures the REST API, database, simulated bank, ProblemDetails errors and OpenAPI/Scalar.
using System.Text.Json.Serialization;
using GameStore.DataAccessLayer;
using GameStore.DomainLayer.Bank;
using GameStore.DomainLayer.Errors;
using GameStore.DomainLayer.Services;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

if (builder.Environment.IsDevelopment())
{
    // The real local connection string lives in this git-ignored file, so the password never goes into git.
    builder.Configuration.AddJsonFile("appsettings.Development.local.json", optional: true, reloadOnChange: true);
    // A file added last would override everything, so add environment variables and command-line args again:
    // they must still win over files (e.g. ConnectionStrings__GameStore set in a shell or CI).
    builder.Configuration.AddEnvironmentVariables();
    builder.Configuration.AddCommandLine(args);
}

var connectionString = builder.Configuration.GetConnectionString("GameStore")
    ?? throw new InvalidOperationException(
        "Connection string 'GameStore' is missing. Put it in src/GameStore.DomainLayer/appsettings.Development.local.json " +
        "(git-ignored) or appsettings.Development.json; see README.md.");

// Data Access Layer: the DbContext is the data access layer (no repositories).
builder.Services.AddDbContext<GameStoreDbContext>(options => options.UseNpgsql(connectionString));

// "now" comes from TimeProvider so tests can use a fake clock (refund rule: 14 days).
builder.Services.AddSingleton(TimeProvider.System);

// Domain Layer: simulated bank (D2). Scoped because it uses the scoped DbContext.
builder.Services.AddScoped<IBankService, SimulatedBankService>();

// Domain Layer services: one per area; scoped like the DbContext they use.
builder.Services.AddScoped<GameSearchService>();
builder.Services.AddScoped<PurchaseService>();
builder.Services.AddScoped<BankDemoService>();
builder.Services.AddScoped<GameListService>();
builder.Services.AddScoped<OrderHistoryService>();
builder.Services.AddScoped<SellerGameService>();
builder.Services.AddScoped<SellerSalesService>();
builder.Services.AddScoped<InterestService>();
builder.Services.AddScoped<RecommendationService>();
builder.Services.AddScoped<RefundService>();

// Errors: services throw ApiException(status, detail); ApiExceptionHandler writes it as ProblemDetails.
// [ApiController] already returns 400 ValidationProblemDetails for malformed JSON / wrong types.
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

builder.Services.AddControllers()
    // Enums are sent as names ("OnSale"), while the DB stores integer codes (D19).
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddOpenApi();

// CORS: the browser UI is served from another origin (http://localhost:5090), so the browser blocks its calls
// unless the API allows that origin. Origins come from config so a demo machine can change them without code.
const string WebUiCorsPolicy = "WebUi";
// No hard-coded fallback: appsettings.json is the single source of truth; missing config = no cross-origin access.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddPolicy(WebUiCorsPolicy, policy => policy
    .WithOrigins(allowedOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()));

var app = builder.Build();

// CORS first (outermost): it answers OPTIONS preflights itself, and it adds its headers when the response starts,
// so ProblemDetails written by the exception handler / status code pages (404, 422, ...) stay readable by the UI.
app.UseCors(WebUiCorsPolicy);

app.UseExceptionHandler();
// Empty error responses (e.g. unknown URL -> 404) also get a ProblemDetails body.
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();               // /openapi/v1.json
    app.MapScalarApiReference();    // /scalar
}

app.MapControllers();

app.Run();

/// <summary>Makes the auto-generated Program class public so API tests (WebApplicationFactory) can use it.</summary>
public partial class Program;
