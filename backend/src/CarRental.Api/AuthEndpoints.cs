using System.Security.Claims;
using CarRental.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/api/auth").WithTags("Authentication");

        auth.MapPost("/login", Login)
            .AllowAnonymous()
            .WithName("Login")
            .WithSummary("Sign in with e-mail and password")
            .WithDescription("Returns a bearer token. Send it as 'Authorization: Bearer <token>' on every other call.")
            .Produces<AccessTokenResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        auth.MapGet("/me", Me)
            .WithName("CurrentUser")
            .WithSummary("The signed-in user and their roles");

        var users = app.MapGroup("/api/users")
            .WithTags("Users")
            .RequireAuthorization(AuthSetup.AdminPolicy);

        users.MapGet("/", ListUsers)
            .WithName("ListUsers")
            .WithSummary("List user accounts (administrators only)");

        users.MapPost("/", CreateUser)
            .WithName("CreateUser")
            .WithSummary("Create a user account (administrators only)")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }

    private static async Task<Results<EmptyHttpResult, ProblemHttpResult>> Login(
        LoginRequest request, SignInManager<IdentityUser> signInManager)
    {
        signInManager.AuthenticationScheme = IdentityConstants.BearerScheme;

        var user = string.IsNullOrWhiteSpace(request.Email)
            ? null
            : await signInManager.UserManager.FindByEmailAsync(request.Email.Trim());

        var result = user is null || string.IsNullOrEmpty(request.Password)
            ? SignInResult.Failed
            : await signInManager.PasswordSignInAsync(user, request.Password, isPersistent: false, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            // The bearer handler has already written the token response.
            return TypedResults.Empty;
        }

        return TypedResults.Problem(
            title: "Sign-in failed",
            detail: result.IsLockedOut
                ? "Too many failed attempts. The account is locked for a few minutes."
                : "Wrong e-mail or password.",
            statusCode: StatusCodes.Status401Unauthorized,
            extensions: new Dictionary<string, object?> { ["code"] = result.IsLockedOut ? "LockedOut" : "InvalidCredentials" });
    }

    private static Ok<CurrentUserDto> Me(ClaimsPrincipal principal) =>
        TypedResults.Ok(new CurrentUserDto(
            principal.FindFirstValue(ClaimTypes.Email) ?? principal.Identity?.Name ?? string.Empty,
            principal.FindAll(ClaimTypes.Role).Select(c => c.Value).Order().ToArray()));

    private static async Task<Ok<IReadOnlyList<UserDto>>> ListUsers(
        UserManager<IdentityUser> userManager, CancellationToken cancellationToken)
    {
        var accounts = await userManager.Users.OrderBy(u => u.Email).ToListAsync(cancellationToken);
        var result = new List<UserDto>(accounts.Count);
        foreach (var account in accounts)
        {
            result.Add(await ToDto(userManager, account));
        }

        return TypedResults.Ok<IReadOnlyList<UserDto>>(result);
    }

    private static async Task<Results<Created<UserDto>, ProblemHttpResult>> CreateUser(
        CreateUserRequest request, UserManager<IdentityUser> userManager)
    {
        var role = Roles.Normalize(request.Role);
        if (role is null)
        {
            return Problem(StatusCodes.Status400BadRequest, "InvalidRole", $"Role must be one of: {string.Join(", ", Roles.All)}.");
        }

        var email = request.Email?.Trim();
        if (string.IsNullOrEmpty(email) || !email.Contains('@', StringComparison.Ordinal))
        {
            return Problem(StatusCodes.Status400BadRequest, "InvalidEmail", "A valid e-mail address is required.");
        }

        if (await userManager.FindByEmailAsync(email) is not null)
        {
            return Problem(StatusCodes.Status409Conflict, "DuplicateUser", $"A user with e-mail '{email}' already exists.");
        }

        var user = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
        var created = await userManager.CreateAsync(user, request.Password ?? string.Empty);
        if (!created.Succeeded)
        {
            return Problem(StatusCodes.Status400BadRequest, "InvalidUser", string.Join(" ", created.Errors.Select(e => e.Description)));
        }

        await userManager.AddToRoleAsync(user, role);
        return TypedResults.Created($"/api/users/{user.Id}", await ToDto(userManager, user));
    }

    private static async Task<UserDto> ToDto(UserManager<IdentityUser> userManager, IdentityUser user) =>
        new(user.Id, user.Email ?? user.UserName ?? string.Empty, (await userManager.GetRolesAsync(user)).Order().ToArray());

    private static ProblemHttpResult Problem(int status, string code, string detail) =>
        TypedResults.Problem(detail: detail, statusCode: status, extensions: new Dictionary<string, object?> { ["code"] = code });
}

public sealed record LoginRequest(string? Email, string? Password);

public sealed record CurrentUserDto(string Email, IReadOnlyList<string> Roles);

public sealed record UserDto(string Id, string Email, IReadOnlyList<string> Roles);

public sealed record CreateUserRequest(string? Email, string? Password, string? Role);
