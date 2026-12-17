using CarRental.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;

namespace CarRental.Api;

public static class AuthSetup
{
    public const string AdminPolicy = "Admin";

    /// <summary>
    /// ASP.NET Core Identity with bearer tokens. Every endpoint requires a signed-in user unless it
    /// opts out with AllowAnonymous; user management also requires the Admin role.
    /// </summary>
    public static IServiceCollection AddCarRentalAuth(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection(AuthOptions.SectionName).Get<AuthOptions>() ?? new AuthOptions();
        services.Configure<AuthOptions>(configuration.GetSection(AuthOptions.SectionName));

        services.AddDataProtection()
            .SetApplicationName("CarRental")
            .PersistKeysToDbContext<AuthDbContext>();

        services.AddAuthentication(IdentityConstants.BearerScheme)
            .AddBearerToken(IdentityConstants.BearerScheme, bearer =>
                bearer.BearerTokenExpiration = TimeSpan.FromHours(options.AccessTokenHours));

        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
            .AddPolicy(AdminPolicy, policy => policy.RequireRole(Roles.Admin));

        services.AddIdentityCore<IdentityUser>(identity =>
            {
                identity.User.RequireUniqueEmail = true;
                identity.Password.RequiredLength = 8;
                identity.Lockout.MaxFailedAccessAttempts = 5;
                identity.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<AuthDbContext>()
            .AddSignInManager()
            .AddDefaultTokenProviders();

        return services;
    }

    /// <summary>Creates the roles, and the first administrator if one is configured.</summary>
    public static async Task SeedAuthAsync(this IServiceProvider services, IConfiguration configuration)
    {
        await using var scope = services.CreateAsyncScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(AuthSetup));

        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        var seed = configuration.GetSection(AuthOptions.SectionName).Get<AuthOptions>()?.SeedAdmin;
        if (string.IsNullOrWhiteSpace(seed?.Email) || string.IsNullOrWhiteSpace(seed.Password)
            || await userManager.FindByEmailAsync(seed.Email) is not null)
        {
            return;
        }

        var admin = new IdentityUser { UserName = seed.Email, Email = seed.Email, EmailConfirmed = true };
        var result = await userManager.CreateAsync(admin, seed.Password);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                "Could not create the seed administrator: " + string.Join(" ", result.Errors.Select(e => e.Description)));
        }

        await userManager.AddToRoleAsync(admin, Roles.Admin);
        logger.LogInformation("Created the seed administrator account");
    }
}
