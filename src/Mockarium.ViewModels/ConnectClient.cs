using System.Text.Json;
using Mockarium.Core;

namespace Mockarium.ViewModels;

/// <summary>An agent client Mockarium can generate connection settings for.</summary>
public sealed record ConnectClient(string Id, string Name, string Destination, string Format)
{
    public static IReadOnlyList<ConnectClient> All { get; } =
    [
        new("vscode", "VS Code", "Paste into .vscode/mcp.json in your project", "JSON"),
        new("cursor", "Cursor", "Paste into ~/.cursor/mcp.json or .cursor/mcp.json", "JSON"),
        new("claude-code", "Claude Code", "Run this once in your terminal", "Terminal"),
        new("generic", "Other clients", "For any MCP client that speaks Streamable HTTP", "JSON")
    ];

    public string Snippet(string studioType, string endpoint)
    {
        var name = $"mockarium-{studioType}";
        return Id switch
        {
            "vscode" => Json(new { servers = new Dictionary<string, object> { [name] = new { type = "http", url = endpoint } } }),
            "cursor" => Json(new { mcpServers = new Dictionary<string, object> { [name] = new { url = endpoint } } }),
            "claude-code" => $"claude mcp add --transport http {name} {endpoint}",
            _ => Json(new { mcpServers = new Dictionary<string, object> { [name] = new { type = "http", url = endpoint } } })
        };
    }

    private static string Json(object value) => JsonSerializer.Serialize(value, MockariumJson.IndentedOptions);
}
