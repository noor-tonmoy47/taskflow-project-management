using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace TaskFlow.SharedKernel;

/// <summary>Protections that every module applies to its endpoints in the same way.</summary>
public static class EndpointConventions
{
    /// <summary>Rate limit policy for endpoints open to anonymous abuse. The API host defines its limits.</summary>
    public const string AuthRateLimit = "auth";

    /// <summary>Lets the web app tell a stale token, which it can refresh, from invalid input.</summary>
    public const string AntiforgeryProblemType = "urn:taskflow:antiforgery";

    /// <summary>
    /// Rejects requests without a valid antiforgery token. Needed because the framework's own check
    /// covers form posts, while this API accepts JSON.
    /// </summary>
    public static TBuilder RequireAntiforgery<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder =>
        builder.AddEndpointFilter(async (context, next) =>
        {
            var antiforgery = context.HttpContext.RequestServices.GetRequiredService<IAntiforgery>();
            return await antiforgery.IsRequestValidAsync(context.HttpContext)
                ? await next(context)
                : Results.Problem(
                    type: AntiforgeryProblemType,
                    title: "The page is out of date",
                    detail: "Refresh the page and try again.",
                    statusCode: StatusCodes.Status400BadRequest);
        });
}
