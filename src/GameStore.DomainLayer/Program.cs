// Domain Layer (startup): configures the REST API, database, simulated bank, ProblemDetails errors and OpenAPI/Scalar.
using System.Text.Json.Serialization;
using GameStore.DataAccessLayer;
using GameStore.DomainLayer.Bank;
using GameStore.DomainLayer.Errors;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// The real local connection string lives in this git-ignored file, so the password never goes into git.
builder.Configuration.AddJsonFile("appsettings.Development.local.json", optional: true, reloadOnChange: true);

var connectionString = builder.Configuration.GetConnectionString("GameStore")
    ?? throw new InvalidOperationException("Connection string 'GameStore' is missing (see appsettings.Development.json).");

// Data Access Layer: the DbContext is the data access layer (no repositories).
builder.Services.AddDbContext<GameStoreDbContext>(options => options.UseNpgsql(connectionString));

// "now" comes from TimeProvider so tests can use a fake clock (refund rule: 14 days).
builder.Services.AddSingleton(TimeProvider.System);

// Domain Layer: simulated bank (D2). Scoped because it uses the scoped DbContext.
builder.Services.AddScoped<IBankService, SimulatedBankService>();

// Errors: services throw ApiException(status, detail); ApiExceptionHandler writes it as ProblemDetails.
// [ApiController] already returns 400 ValidationProblemDetails for malformed JSON / wrong types.
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

builder.Services.AddControllers()
    // Enums are sent as names ("OnSale"), while the DB stores integer codes (D19).
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddOpenApi();

var app = builder.Build();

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
