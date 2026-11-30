using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace Mockarium.Api;

/// <summary>Creates a workspace containing simulated services.</summary>
public sealed record CreateWorkspaceRequest
{
    [Required, MaxLength(80)]
    public required string Name { get; init; }
}

/// <summary>A persisted workspace.</summary>
public sealed record WorkspaceResponse(string Id, string Name, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

/// <summary>A database field. Types are text, email, number, boolean, date or relation.</summary>
public sealed record DatabaseFieldDto
{
    [Required, MaxLength(80)]
    public required string Id { get; init; }
    [Required, RegularExpression("^[a-z][a-z0-9_]{0,39}$")]
    public required string Name { get; init; }
    [Required, MaxLength(60)]
    public required string Label { get; init; }
    [Required]
    public required string Type { get; init; }
    public bool Required { get; init; }
    public string? RelationTo { get; init; }
}

/// <summary>A table and its validated fields. RelationTo refers to another table's name.</summary>
public sealed record DatabaseTableDto
{
    [Required, RegularExpression("^[a-z][a-z0-9_]{0,39}$")]
    public required string Id { get; init; }
    [Required, RegularExpression("^[a-z][a-z0-9_]{0,39}$")]
    public required string Name { get; init; }
    [Required, MaxLength(60)]
    public required string Label { get; init; }
    [Required, MinLength(1), MaxLength(20)]
    public required DatabaseFieldDto[] Fields { get; init; }
}

/// <summary>Creates an empty database with a custom model, or the starter database when Tables is omitted.</summary>
public sealed record CreateDatabaseRequest
{
    [MinLength(1), MaxLength(12)]
    public DatabaseTableDto[]? Tables { get; init; }
}

/// <summary>Replaces the schema, preserving records subject to existing model validation.</summary>
public sealed record UpdateDatabaseModelRequest
{
    [Required, MinLength(1), MaxLength(12)]
    public required DatabaseTableDto[] Tables { get; init; }
}

/// <summary>The database schema.</summary>
public sealed record DatabaseModelResponse(DatabaseTableDto[] Tables);

/// <summary>A configured database and its MCP listener status in this API process.</summary>
public sealed record DatabaseResponse(string ServerId, string WorkspaceId, bool Running, string? Endpoint);

/// <summary>Values for a new record or a full replacement of an existing record.</summary>
public sealed record SaveDatabaseRecordRequest
{
    [Required]
    public required Dictionary<string, JsonElement> Values { get; init; }
}

/// <summary>A database record with its generated ID and typed JSON values.</summary>
public sealed record DatabaseRecordResponse(string Id, IReadOnlyDictionary<string, JsonElement> Values);
