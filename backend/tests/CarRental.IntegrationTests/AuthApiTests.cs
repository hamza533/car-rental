using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace CarRental.IntegrationTests;

[Collection(ApiCollection.Name)]
public class AuthApiTests(ApiFactory factory)
{
    private static async Task<string?> ReadErrorCode(HttpResponseMessage response)
    {
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return problem.RootElement.TryGetProperty("code", out var code) ? code.GetString() : null;
    }

    [Theory]
    [InlineData("GET", "/api/rentals")]
    [InlineData("GET", "/api/rentals/B-1")]
    [InlineData("GET", "/api/pricing")]
    [InlineData("POST", "/api/deliveries")]
    [InlineData("POST", "/api/returns")]
    [InlineData("GET", "/api/auth/me")]
    [InlineData("GET", "/api/users")]
    public async Task Every_endpoint_requires_a_signed_in_user(string method, string path)
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), path)
        {
            Content = method == "POST" ? JsonContent.Create(new { }) : null,
        };

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task An_invalid_token_is_rejected()
    {
        using var client = factory.CreateClient("not-a-real-token");
        var response = await client.GetAsync("/api/rentals");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Health_check_is_public()
    {
        using var client = factory.CreateClient();
        var response = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Login_returns_a_bearer_token()
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email = ApiFactory.ClerkEmail, password = ApiFactory.ClerkPassword });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Bearer", body.RootElement.GetProperty("tokenType").GetString());
        Assert.False(string.IsNullOrEmpty(body.RootElement.GetProperty("accessToken").GetString()));
        Assert.True(body.RootElement.GetProperty("expiresIn").GetInt64() > 0);
    }

    [Theory]
    [InlineData(ApiFactory.ClerkEmail, "wrong-password")]
    [InlineData("nobody@test.local", "Whatever-1")]
    [InlineData("", "")]
    public async Task Login_with_wrong_credentials_is_rejected_without_saying_which_part_was_wrong(string email, string password)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("InvalidCredentials", await ReadErrorCode(response));
    }

    [Fact]
    public async Task Account_is_locked_after_five_failed_attempts()
    {
        using var admin = factory.CreateAdminClient();
        var email = $"locked-{Guid.NewGuid():N}@test.local";
        (await admin.PostAsJsonAsync("/api/users", new { email, password = "Right-Pass-1", role = "Clerk" })).EnsureSuccessStatusCode();

        using var client = factory.CreateClient();
        for (var i = 0; i < 5; i++)
        {
            await client.PostAsJsonAsync("/api/auth/login", new { email, password = "Wrong-Pass-1" });
        }

        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "Right-Pass-1" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("LockedOut", await ReadErrorCode(response));
    }

    [Fact]
    public async Task Me_returns_the_user_and_roles()
    {
        using var client = factory.CreateClerkClient();
        var me = await client.GetFromJsonAsync<JsonElement>("/api/auth/me");

        Assert.Equal(ApiFactory.ClerkEmail, me.GetProperty("email").GetString());
        Assert.Equal(["Clerk"], me.GetProperty("roles").EnumerateArray().Select(r => r.GetString()));
    }

    [Fact]
    public async Task A_clerk_cannot_manage_users()
    {
        using var client = factory.CreateClerkClient();

        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/users")).StatusCode);
        var create = await client.PostAsJsonAsync("/api/users", new { email = "x@test.local", password = "Some-Pass-1", role = "Admin" });
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
    }

    [Fact]
    public async Task An_admin_can_create_a_user_who_can_then_sign_in()
    {
        using var admin = factory.CreateAdminClient();
        var email = $"new-{Guid.NewGuid():N}@test.local";

        var created = await admin.PostAsJsonAsync("/api/users", new { email, password = "New-Pass-12", role = "clerk" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var users = await admin.GetFromJsonAsync<JsonElement>("/api/users");
        Assert.Contains(users.EnumerateArray(), u => u.GetProperty("email").GetString() == email);

        var token = await factory.LoginAsync(email, "New-Pass-12");
        using var client = factory.CreateClient(token);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/rentals")).StatusCode);
    }

    [Theory]
    [InlineData("dup", "Good-Pass-1", "Clerk", HttpStatusCode.Conflict, "DuplicateUser")]
    [InlineData("new", "short", "Clerk", HttpStatusCode.BadRequest, "InvalidUser")]
    [InlineData("new", "Good-Pass-1", "Owner", HttpStatusCode.BadRequest, "InvalidRole")]
    [InlineData("not-an-email", "Good-Pass-1", "Clerk", HttpStatusCode.BadRequest, "InvalidEmail")]
    public async Task Creating_an_invalid_user_is_rejected(string kind, string password, string role, HttpStatusCode status, string code)
    {
        using var admin = factory.CreateAdminClient();
        var email = kind switch
        {
            "dup" => ApiFactory.ClerkEmail,
            "new" => $"bad-{Guid.NewGuid():N}@test.local",
            _ => kind,
        };

        var response = await admin.PostAsJsonAsync("/api/users", new { email, password, role });

        Assert.Equal(status, response.StatusCode);
        Assert.Equal(code, await ReadErrorCode(response));
    }
}
