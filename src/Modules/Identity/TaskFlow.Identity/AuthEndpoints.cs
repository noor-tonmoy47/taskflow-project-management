using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TaskFlow.Identity.Contracts;
using TaskFlow.SharedKernel;

namespace TaskFlow.Identity;

public sealed record AntiforgeryToken(string Token);

internal static class AuthEndpoints
{
    /// <summary>Verified when no account matches, so response time does not reveal which emails exist.</summary>
    private static readonly string DecoyHash = new PasswordHasher<User>().HashPassword(new User(), Guid.NewGuid().ToString());

    public static void Map(IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/api/auth").WithTags("Auth");
        auth.MapGet("/antiforgery", GetAntiforgeryToken).WithName("GetAntiforgeryToken");
        auth.MapGet("/me", GetCurrentUser).WithName("GetCurrentUser")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        var changes = auth.MapGroup("").RequireAntiforgery().ProducesProblem(StatusCodes.Status400BadRequest);
        changes.MapPost("/sign-out", SignOut).WithName("SignOut");

        var guarded = changes.MapGroup("")
            .RequireRateLimiting(EndpointConventions.AuthRateLimit)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
        guarded.MapPost("/register", Register).WithName("Register");
        guarded.MapPost("/sign-in", SignIn).WithName("SignIn")
            .ProducesProblem(StatusCodes.Status401Unauthorized);
    }

    private static Ok<AntiforgeryToken> GetAntiforgeryToken(HttpContext context, IAntiforgery antiforgery) =>
        TypedResults.Ok(new AntiforgeryToken(antiforgery.GetAndStoreTokens(context).RequestToken!));

    private static async Task<Results<Ok<UserSummary>, UnauthorizedHttpResult>> GetCurrentUser(
        ClaimsPrincipal principal, UserManager<User> users) =>
        await users.GetUserAsync(principal) is { } user ? TypedResults.Ok(user.ToSummary()) : TypedResults.Unauthorized();

    private static async Task<Results<Ok<UserSummary>, ValidationProblem>> Register(
        Registration registration, UserManager<User> users, SignInManager<User> signIn)
    {
        var errors = registration.Validate();
        if (errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var email = registration.Email!.Trim();
        var user = new User { Id = Guid.CreateVersion7(), DisplayName = registration.DisplayName!.Trim(), Email = email, UserName = email };
        try
        {
            var result = await users.CreateAsync(user, registration.Password!);
            if (!result.Succeeded)
            {
                return TypedResults.ValidationProblem(ToFieldErrors(result));
            }
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Another request registered this email after the uniqueness check above.
            return TypedResults.ValidationProblem(EmailTaken());
        }

        await signIn.SignInAsync(user, isPersistent: true);
        return TypedResults.Ok(user.ToSummary());
    }

    private static async Task<Results<Ok<UserSummary>, ProblemHttpResult>> SignIn(
        Credentials credentials, UserManager<User> users, SignInManager<User> signIn, IPasswordHasher<User> hasher)
    {
        var password = credentials.Password ?? "";
        var user = await users.FindByEmailAsync(credentials.Email?.Trim() ?? "");
        if (user is null)
        {
            hasher.VerifyHashedPassword(new User(), DecoyHash, password);
            return Refused();
        }

        var result = await signIn.PasswordSignInAsync(user, password, isPersistent: true, lockoutOnFailure: true);
        return result.Succeeded ? TypedResults.Ok(user.ToSummary()) : Refused();

        // One answer for every failure, including a locked account, so it does not reveal which emails exist.
        static ProblemHttpResult Refused() => TypedResults.Problem(
            title: "Could not sign in",
            detail: "The email or password is incorrect. After several failed attempts, sign-in is paused for 15 minutes.",
            statusCode: StatusCodes.Status401Unauthorized);
    }

    private static async Task<NoContent> SignOut(SignInManager<User> signIn)
    {
        await signIn.SignOutAsync();
        return TypedResults.NoContent();
    }

    private static Dictionary<string, string[]> ToFieldErrors(IdentityResult result) =>
        result.Errors.Any(e => e.Code is nameof(IdentityErrorDescriber.DuplicateEmail) or nameof(IdentityErrorDescriber.DuplicateUserName))
            ? EmailTaken()
            : new() { ["password"] = [.. result.Errors.Select(e => e.Description)] };

    private static Dictionary<string, string[]> EmailTaken() =>
        new() { ["email"] = ["This email is already registered. Sign in instead."] };
}
