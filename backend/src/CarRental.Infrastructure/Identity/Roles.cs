namespace CarRental.Infrastructure.Identity;

/// <summary>The roles a user can have.</summary>
public static class Roles
{
    /// <summary>Registers deliveries and returns and sees all rentals.</summary>
    public const string Clerk = "Clerk";

    /// <summary>Everything a clerk can do, plus managing user accounts.</summary>
    public const string Admin = "Admin";

    public static IReadOnlyList<string> All { get; } = [Admin, Clerk];

    public static string? Normalize(string? role) =>
        All.FirstOrDefault(r => string.Equals(r, role?.Trim(), StringComparison.OrdinalIgnoreCase));
}
