using System.Text.Json.Serialization;
using CarRental.Api;
using CarRental.Infrastructure;
using CarRental.Infrastructure.Identity;
using CarRental.Infrastructure.Persistence;
using CarRental.Infrastructure.Pricing;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("CarRental")
    ?? throw new InvalidOperationException("Connection string 'CarRental' is not configured.");

builder.Services.AddCarRental(connectionString);
builder.Services.AddCarRentalAuth(builder.Configuration);
builder.Services.AddOptions<PricingOptions>()
    .Bind(builder.Configuration.GetSection(PricingOptions.SectionName))
    .Validate(o => o.BaseDailyRate >= 0 && o.BaseKmPrice >= 0, "Pricing rates cannot be negative.")
    .ValidateOnStart();

builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<RentalExceptionHandler>();
builder.Services.AddOpenApi(options => options.AddDocumentTransformer<BearerSecuritySchemeTransformer>());

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<CarRentalDbContext>().Database.MigrateAsync();
    await scope.ServiceProvider.GetRequiredService<AuthDbContext>().Database.MigrateAsync();
}

await app.Services.SeedAuthAsync(app.Configuration);

app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.MapScalarApiReference().AllowAnonymous();
}

app.MapAuthEndpoints();
app.MapRentalEndpoints();
app.MapGet("/health", () => TypedResults.Ok(new { status = "ok" })).AllowAnonymous().ExcludeFromDescription();

await app.RunAsync();

/// <summary>Exposed so the integration tests can start the API in memory.</summary>
public partial class Program;
