using Microsoft.EntityFrameworkCore;

namespace TaskFlow.Projects;

internal sealed class ProjectDbContext(DbContextOptions<ProjectDbContext> options) : DbContext(options)
{
    public const string Schema = "projects";

    public DbSet<Project> Projects => Set<Project>();
    public DbSet<Column> Columns => Set<Column>();
    public DbSet<TaskItem> Tasks => Set<TaskItem>();

    /// <summary>Look columns and tasks up through these, so an ID from another project finds nothing.</summary>
    public IQueryable<Column> ColumnsOf(Guid projectId) => Columns.Where(c => c.ProjectId == projectId);

    public IQueryable<TaskItem> TasksOf(Guid projectId) =>
        from task in Tasks
        join column in Columns on task.ColumnId equals column.Id
        where column.ProjectId == projectId
        select task;

    protected override void ConfigureConventions(ModelConfigurationBuilder configuration) =>
        configuration.Properties<TaskPriority>().HaveConversion<string>().HaveMaxLength(10);

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Sorts by character code, which is the order PositionKey relies on.
        const string byCharacterCode = "C";

        builder.HasDefaultSchema(Schema);

        builder.Entity<Project>(project =>
        {
            project.ToTable("projects");
            project.Property(p => p.Name).HasMaxLength(Project.MaxNameLength);
            project.HasIndex(p => p.WorkspaceId);
        });

        builder.Entity<Column>(column =>
        {
            column.ToTable("columns");
            column.Property(c => c.Name).HasMaxLength(Column.MaxNameLength);
            column.Property(c => c.Position).UseCollation(byCharacterCode);
            column.HasOne<Project>().WithMany().HasForeignKey(c => c.ProjectId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<TaskItem>(task =>
        {
            task.ToTable("tasks");
            task.Property(t => t.Title).HasMaxLength(TaskItem.MaxTitleLength);
            task.Property(t => t.Description).HasMaxLength(TaskItem.MaxDescriptionLength);
            task.Property(t => t.Position).UseCollation(byCharacterCode);
            task.Property(t => t.Version).IsConcurrencyToken();

            // The database itself refuses to delete a column that has tasks, even one added at the same moment.
            task.HasOne<Column>().WithMany().HasForeignKey(t => t.ColumnId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
