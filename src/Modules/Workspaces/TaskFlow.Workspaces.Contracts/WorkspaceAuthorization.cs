using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using TaskFlow.SharedKernel;

namespace TaskFlow.Workspaces.Contracts;

/// <summary>The person making a request, as a member of the workspace in its address.</summary>
public sealed record WorkspaceMember(Guid UserId, WorkspaceRole Role);

/// <summary>The one permission check for every endpoint under <c>/api/workspaces/{workspaceId}</c>, in any module.</summary>
public static class WorkspaceAuthorization
{
    /// <summary>Handlers must also take this parameter, or the API description leaves it out.</summary>
    public const string RouteParameter = "workspaceId";

    /// <summary>
    /// Requires sign-in and at least <paramref name="minimum"/>. People outside the workspace get 404, so they cannot
    /// tell whether it exists. The role is read on every request, so a change takes effect immediately.
    /// </summary>
    public static TBuilder RequireWorkspaceRole<TBuilder>(this TBuilder builder, WorkspaceRole minimum)
        where TBuilder : IEndpointConventionBuilder =>
        builder.RequireAuthorization().AddEndpointFilter(async (context, next) =>
        {
            var http = context.HttpContext;
            var workspaceId = Guid.Parse((string)http.GetRouteValue(RouteParameter)!);
            var userId = http.User.UserId();
            var access = http.RequestServices.GetRequiredService<IWorkspaceAccess>();

            if (await access.GetRoleAsync(workspaceId, userId, http.RequestAborted) is not { } role)
            {
                return TypedResults.NotFound();
            }

            if (role < minimum)
            {
                return TypedResults.Forbid();
            }

            http.Features.Set(new WorkspaceMember(userId, role));
            return await next(context);
        });

    /// <summary>The member that <see cref="RequireWorkspaceRole"/> admitted.</summary>
    public static WorkspaceMember WorkspaceMember(this HttpContext context) =>
        context.Features.Get<WorkspaceMember>()
        ?? throw new InvalidOperationException($"This endpoint must use {nameof(RequireWorkspaceRole)}.");
}
