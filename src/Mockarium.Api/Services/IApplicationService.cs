namespace Mockarium.Api.Services;

public interface IApplicationService
{
    WorkspaceResponse[] ListWorkspaces(CancellationToken ct);
    WorkspaceResponse GetWorkspace(string workspaceId, CancellationToken ct);
    WorkspaceResponse CreateWorkspace(CreateWorkspaceRequest request, CancellationToken ct);
    WorkspaceResponse UpdateWorkspace(string workspaceId, UpdateWorkspaceRequest request, CancellationToken ct);
    WorkspaceResponse SelectWorkspace(string workspaceId, CancellationToken ct);
    Task DeleteWorkspaceAsync(string workspaceId, CancellationToken ct);
    StudioResponse[] ListStudios(string workspaceId, CancellationToken ct);
    StudioResponse GetStudio(string workspaceId, string type, CancellationToken ct);
    StudioResponse CreateStudio(string workspaceId, CreateStudioRequest request, CancellationToken ct);
    Task<StudioResponse> StartStudioAsync(string workspaceId, string type, CancellationToken ct);
    Task<StudioResponse> StopStudioAsync(string workspaceId, string type, CancellationToken ct);
    Task ResetStudioAsync(string workspaceId, string type, CancellationToken ct);
    ApplicationSettingsResponse GetSettings(CancellationToken ct);
    ApplicationSettingsResponse UpdateSettings(UpdateApplicationSettingsRequest request, CancellationToken ct);
    ExecutionResponse[] ListExecutions(string workspaceId, int limit, CancellationToken ct);
}
