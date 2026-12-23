using System.Text.Json.Serialization;

namespace TaskFlow.Workspaces.Contracts;

/// <summary>What someone may do in a workspace, from least to most. Each role includes the ones before it.</summary>
[JsonConverter(typeof(WorkspaceRoleConverter))]
public enum WorkspaceRole
{
    Viewer,
    Member,
    Admin,
    Owner,
}

/// <summary>Accepts role names only, so a number cannot smuggle in a role that does not exist.</summary>
public sealed class WorkspaceRoleConverter() : JsonStringEnumConverter<WorkspaceRole>(namingPolicy: null, allowIntegerValues: false);
