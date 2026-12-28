using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TaskFlow.Workspaces.Contracts;

namespace TaskFlow.Projects;

public static class ProjectsModule
{
    public static IServiceCollection AddProjectsModule(this IServiceCollection services) =>
        services.AddDbContext<ProjectDbContext>((provider, options) => options.UseNpgsql(
            provider.GetRequiredService<IConfiguration>().GetConnectionString("Database"),
            npgsql => npgsql.MigrationsHistoryTable("__migrations", ProjectDbContext.Schema)));

    public static IEndpointRouteBuilder MapProjectsModule(this IEndpointRouteBuilder app)
    {
        var projects = app.MapGroup($"/api/workspaces/{{{WorkspaceAuthorization.RouteParameter}:guid}}/projects").WithTags("Projects")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);
        ProjectEndpoints.Map(projects);
        ColumnEndpoints.Map(projects);
        TaskEndpoints.Map(projects);
        return app;
    }

    public static async Task MigrateProjectsAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ProjectDbContext>().Database.MigrateAsync();
    }
}
