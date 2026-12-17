namespace CarRental.Api;

public sealed class AuthOptions
{
    public const string SectionName = "Auth";

    /// <summary>How long a login lasts. Default: one working shift.</summary>
    public double AccessTokenHours { get; set; } = 8;

    /// <summary>
    /// The first administrator, created on start-up when no user with this e-mail exists.
    /// Leave empty to create no account (for example once real accounts are set up).
    /// </summary>
    public SeedAdminOptions SeedAdmin { get; set; } = new();
}

public sealed class SeedAdminOptions
{
    public string? Email { get; set; }

    public string? Password { get; set; }
}
