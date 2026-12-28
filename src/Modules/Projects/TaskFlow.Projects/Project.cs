using System.Text.Json.Serialization;

namespace TaskFlow.Projects;

internal sealed class Project
{
    public const int MaxNameLength = 80;

    public required Guid Id { get; init; }

    /// <summary>Belongs to the Workspaces module, so there is no foreign key.</summary>
    public required Guid WorkspaceId { get; init; }
    public required string Name { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }

    /// <summary>When set, the project can be viewed but not changed.</summary>
    public DateTimeOffset? ArchivedAt { get; init; }
}

internal sealed class Column
{
    public const int MaxNameLength = 40;

    public required Guid Id { get; init; }
    public required Guid ProjectId { get; init; }
    public required string Name { get; init; }

    /// <summary>Sorts the columns of a project. See <see cref="PositionKey"/>.</summary>
    public required string Position { get; init; }
}

/// <summary>A task on the board. Not called Task, which in .NET means something else.</summary>
internal sealed class TaskItem
{
    public const int MaxTitleLength = 200;
    public const int MaxDescriptionLength = 5_000;
    public const int MaxLabels = 10;
    public const int MaxLabelLength = 30;

    public required Guid Id { get; init; }
    public required Guid ColumnId { get; init; }
    public required string Title { get; set; }
    public string Description { get; set; } = "";

    /// <summary>May be someone who has since left the workspace.</summary>
    public Guid? AssigneeId { get; set; }
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;
    public DateOnly? DueDate { get; set; }
    public string[] Labels { get; set; } = [];

    /// <summary>Sorts the tasks of a column. See <see cref="PositionKey"/>.</summary>
    public required string Position { get; init; }

    /// <summary>Raised by every change, so a save based on an older version can be refused.</summary>
    public int Version { get; set; } = 1;
    public required DateTimeOffset CreatedAt { get; init; }
}

[JsonConverter(typeof(TaskPriorityConverter))]
public enum TaskPriority
{
    Low,
    Medium,
    High,
}

/// <summary>Accepts names only, so a number cannot stand for a priority that does not exist.</summary>
public sealed class TaskPriorityConverter() : JsonStringEnumConverter<TaskPriority>(namingPolicy: null, allowIntegerValues: false);
