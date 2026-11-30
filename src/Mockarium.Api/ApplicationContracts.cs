using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace Mockarium.Api;

/// <summary>Renames an existing workspace.</summary>
public sealed record UpdateWorkspaceRequest
{
    [Required, MaxLength(80)]
    public required string Name { get; init; }
}

/// <summary>Creates a studio with its starter data. Each type can be configured once per workspace.</summary>
public sealed record CreateStudioRequest
{
    [Required, RegularExpression("^(email|database|calendar)$")]
    public required string Type { get; init; }
}

/// <summary>A configured studio and the MCP listener owned by this API process.</summary>
public sealed record StudioResponse(string ServerId, string WorkspaceId, string Type, string Name,
    DateTimeOffset CreatedAt, bool Running, string? Endpoint);

/// <summary>Device-wide appearance and motion preferences and the active workspace.</summary>
public sealed record ApplicationSettingsResponse(bool NightMode, bool ReduceMotion, string? ActiveWorkspaceId);

/// <summary>Replaces device-wide appearance and motion preferences.</summary>
public sealed record UpdateApplicationSettingsRequest
{
    public required bool NightMode { get; init; }
    public required bool ReduceMotion { get; init; }
}

/// <summary>A captured agent tool execution in a workspace.</summary>
public sealed record ExecutionResponse(string Id, string WorkspaceId, string ServerName, string ToolName,
    JsonElement Input, JsonElement? Output, int DurationMs, bool Success, string? Error, DateTimeOffset CreatedAt);
