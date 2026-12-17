using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

namespace CarRental.IntegrationTests;

/// <summary>
/// Starts the real API in memory against a throwaway PostgreSQL container,
/// so the tests cover HTTP, JSON, EF Core mappings, migrations and database constraints.
/// Requires Docker.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const decimal BaseDailyRate = 500m;
    public const decimal BaseKmPrice = 2.5m;
    public const string AdminEmail = "admin@test.local";
    public const string AdminPassword = "Admin-Pass-1";
    public const string ClerkEmail = "clerk@test.local";
    public const string ClerkPassword = "Clerk-Pass-1";

    private string? _adminToken;
    private string? _clerkToken;

    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:17.6-alpine").Build();

    public static JsonSerializerOptions Json { get; } = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public async Task InitializeAsync()
    {
        await _database.StartAsync();

        // The admin is seeded from configuration; the clerk is created through the API like a real one.
        _adminToken = await LoginAsync(AdminEmail, AdminPassword);
        using var admin = CreateClient(_adminToken);
        var created = await admin.PostAsJsonAsync("/api/users", new { email = ClerkEmail, password = ClerkPassword, role = "Clerk" });
        created.EnsureSuccessStatusCode();
        _clerkToken = await LoginAsync(ClerkEmail, ClerkPassword);
    }

    /// <summary>A client signed in as a clerk: the normal user of the rental endpoints.</summary>
    public HttpClient CreateClerkClient() => CreateClient(_clerkToken ?? throw new InvalidOperationException("Not initialised."));

    public HttpClient CreateAdminClient() => CreateClient(_adminToken ?? throw new InvalidOperationException("Not initialised."));

    public HttpClient CreateClient(string accessToken)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client;
    }

    public async Task<string> LoginAsync(string email, string password)
    {
        using var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return body.RootElement.GetProperty("accessToken").GetString()!;
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await _database.DisposeAsync();
        await DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:CarRental", _database.GetConnectionString());
        builder.UseSetting("Database:MigrateOnStartup", "true");
        builder.UseSetting("Auth:SeedAdmin:Email", AdminEmail);
        builder.UseSetting("Auth:SeedAdmin:Password", AdminPassword);
        builder.UseSetting("Pricing:BaseDailyRate", BaseDailyRate.ToString(System.Globalization.CultureInfo.InvariantCulture));
        builder.UseSetting("Pricing:BaseKmPrice", BaseKmPrice.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "api";
}
