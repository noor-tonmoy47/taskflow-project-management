using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskFlow.Workspaces.Contracts;

namespace TaskFlow.Projects;

internal static class ProjectAccess
{
    /// <summary>Handlers must also take this parameter, or the API description leaves it out.</summary>
    public const string RouteParameter = "projectId";

    /// <summary>
    /// Requires the project in the address to belong to the workspace in the address. Add it after the role check, so that
    /// people outside the workspace learn nothing. Archived projects are refused unless <paramref name="allowArchived"/> is set.
    /// </summary>
    public static RouteHandlerBuilder RequireProject(this RouteHandlerBuilder builder, bool allowArchived = false)
    {
        if (!allowArchived)
        {
            builder.ProducesProblem(StatusCodes.Status409Conflict);
        }

        return builder.AddEndpointFilter(async (context, next) =>
        {
            var http = context.HttpContext;
            var workspaceId = Guid.Parse((string)http.GetRouteValue(WorkspaceAuthorization.RouteParameter)!);
            var projectId = Guid.Parse((string)http.GetRouteValue(RouteParameter)!);
            var project = await http.RequestServices.GetRequiredService<ProjectDbContext>().Projects
                .Where(p => p.Id == projectId && p.WorkspaceId == workspaceId)
                .Select(p => new { IsArchived = p.ArchivedAt != null })
                .SingleOrDefaultAsync(http.RequestAborted);

            return project switch
            {
                null => TypedResults.NotFound(),
                { IsArchived: true } when !allowArchived =>
                    Conflict("Project is archived", "This project is archived. Restore it to make changes."),
                _ => await next(context),
            };
        });
    }

    public static ProblemHttpResult Conflict(string title, string detail) =>
        TypedResults.Problem(title: title, detail: detail, statusCode: StatusCodes.Status409Conflict);
}
