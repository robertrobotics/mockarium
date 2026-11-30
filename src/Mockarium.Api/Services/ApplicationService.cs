using System.Globalization;
using Mockarium.Core;
using Mockarium.Core.Mcp;
using Mockarium.Core.Storage;

namespace Mockarium.Api.Services;

public sealed class ApplicationService(MockariumStore store, McpRuntime runtime) : IApplicationService, IDisposable
{
    private readonly SemaphoreSlim _lifecycle = new(1, 1);

    public WorkspaceResponse[] ListWorkspaces(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return store.ListWorkspaces().Select(ToResponse).ToArray();
    }

    public WorkspaceResponse GetWorkspace(string workspaceId, CancellationToken ct) =>
        ListWorkspaces(ct).SingleOrDefault(workspace => workspace.Id == workspaceId)
        ?? throw new KeyNotFoundException("Workspace not found.");

    public WorkspaceResponse CreateWorkspace(CreateWorkspaceRequest request, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return ToResponse(store.CreateWorkspace(request.Name));
    }

    public WorkspaceResponse UpdateWorkspace(string workspaceId, UpdateWorkspaceRequest request, CancellationToken ct)
    {
        GetWorkspace(workspaceId, ct);
        return ToResponse(store.RenameWorkspace(workspaceId, request.Name));
    }

    public WorkspaceResponse SelectWorkspace(string workspaceId, CancellationToken ct)
    {
        var workspace = GetWorkspace(workspaceId, ct);
        store.SelectWorkspace(workspaceId);
        return workspace;
    }

    public async Task DeleteWorkspaceAsync(string workspaceId, CancellationToken ct)
    {
        await _lifecycle.WaitAsync(ct);
        try
        {
            GetWorkspace(workspaceId, ct);
            await runtime.StopWorkspaceAsync(workspaceId, ct);
            store.DeleteWorkspace(workspaceId);
        }
        finally { _lifecycle.Release(); }
    }

    public StudioResponse[] ListStudios(string workspaceId, CancellationToken ct)
    {
        GetWorkspace(workspaceId, ct);
        return store.ListServers(workspaceId).Select(server => ToResponse(
            runtime.GetServer(workspaceId, server.Id) ?? throw new KeyNotFoundException("Studio not found."))).ToArray();
    }

    public StudioResponse GetStudio(string workspaceId, string type, CancellationToken ct)
    {
        ValidateType(type);
        return ListStudios(workspaceId, ct).SingleOrDefault(studio => studio.Type == type)
            ?? throw new KeyNotFoundException("Studio not found.");
    }

    public StudioResponse CreateStudio(string workspaceId, CreateStudioRequest request, CancellationToken ct)
    {
        GetWorkspace(workspaceId, ct);
        ValidateType(request.Type);
        return ToResponse(store.AddServer(workspaceId, request.Type));
    }

    public async Task<StudioResponse> StartStudioAsync(string workspaceId, string type, CancellationToken ct)
    {
        await _lifecycle.WaitAsync(ct);
        try
        {
            var studio = GetStudio(workspaceId, type, ct);
            return ToResponse(await runtime.StartAsync(workspaceId, studio.ServerId, ct));
        }
        finally { _lifecycle.Release(); }
    }

    public async Task<StudioResponse> StopStudioAsync(string workspaceId, string type, CancellationToken ct)
    {
        await _lifecycle.WaitAsync(ct);
        try
        {
            var studio = GetStudio(workspaceId, type, ct);
            return ToResponse(await runtime.StopAsync(workspaceId, studio.ServerId, ct));
        }
        finally { _lifecycle.Release(); }
    }

    public async Task ResetStudioAsync(string workspaceId, string type, CancellationToken ct)
    {
        await _lifecycle.WaitAsync(ct);
        try
        {
            GetStudio(workspaceId, type, ct);
            switch (type)
            {
                case "email": store.ResetEmail(workspaceId); break;
                case "database": store.ResetDatabase(workspaceId); break;
                case "calendar": store.ResetCalendar(workspaceId); break;
            }
        }
        finally { _lifecycle.Release(); }
    }

    public ApplicationSettingsResponse GetSettings(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return new(store.GetNightMode(), store.GetReduceMotion(), store.GetActiveWorkspaceId());
    }

    public ApplicationSettingsResponse UpdateSettings(UpdateApplicationSettingsRequest request, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        store.SetNightMode(request.NightMode);
        store.SetReduceMotion(request.ReduceMotion);
        return GetSettings(ct);
    }

    public ExecutionResponse[] ListExecutions(string workspaceId, int limit, CancellationToken ct)
    {
        GetWorkspace(workspaceId, ct);
        return store.ListEvents(workspaceId, limit).Select(entry => new ExecutionResponse(
            entry.Id, entry.WorkspaceId, entry.ServerName, entry.ToolName, entry.Input, entry.Output,
            entry.DurationMs, entry.Success, entry.Error, ParseInstant(entry.CreatedAt))).ToArray();
    }

    private static void ValidateType(string type)
    {
        if (type is not ("email" or "database" or "calendar"))
            throw new ArgumentException("Studio type must be email, database or calendar.");
    }

    private static WorkspaceResponse ToResponse(Workspace workspace) =>
        new(workspace.Id, workspace.Name, ParseInstant(workspace.CreatedAt), ParseInstant(workspace.UpdatedAt));

    private static StudioResponse ToResponse(MockServer server) =>
        new(server.Id, server.WorkspaceId, server.Type, server.Name, ParseInstant(server.CreatedAt), server.Running, server.Endpoint);

    internal static DateTimeOffset ParseInstant(string value) => DateTimeOffset.Parse(value, CultureInfo.InvariantCulture);

    public void Dispose() => _lifecycle.Dispose();
}
