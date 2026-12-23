using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TaskFlow.Workspaces.Contracts;

namespace TaskFlow.Workspaces;

public static class WorkspacesModule
{
    public static IServiceCollection AddWorkspacesModule(this IServiceCollection services)
    {
        services.AddDbContext<WorkspaceDbContext>((provider, options) => options.UseNpgsql(
            provider.GetRequiredService<IConfiguration>().GetConnectionString("Database"),
            npgsql => npgsql.MigrationsHistoryTable("__migrations", WorkspaceDbContext.Schema)));
        services.AddScoped<IWorkspaceAccess>(provider => provider.GetRequiredService<WorkspaceDbContext>());
        return services;
    }

    public static IEndpointRouteBuilder MapWorkspacesModule(this IEndpointRouteBuilder app)
    {
        WorkspaceEndpoints.Map(app);
        MemberEndpoints.Map(app);
        InvitationEndpoints.Map(app);
        return app;
    }

    public static async Task MigrateWorkspacesAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<WorkspaceDbContext>().Database.MigrateAsync();
    }
}
