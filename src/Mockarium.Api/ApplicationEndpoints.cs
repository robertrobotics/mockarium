using Mockarium.Api.Services;

namespace Mockarium.Api;

public static class ApplicationEndpoints
{
    public static void MapApplication(this WebApplication app)
    {
        var settings = app.MapGroup("/api/settings").WithTags("Application");
        settings.MapGet("/", (IApplicationService service, CancellationToken ct) => TypedResults.Ok(service.GetSettings(ct)))
            .WithName("GetApplicationSettings").WithSummary("Get device-wide preferences and active workspace.");
        settings.MapPut("/", (UpdateApplicationSettingsRequest request, IApplicationService service, CancellationToken ct) =>
            TypedResults.Ok(service.UpdateSettings(request, ct)))
            .WithName("UpdateApplicationSettings").WithSummary("Replace appearance and motion preferences.").ProducesValidationProblem();

        var workspaces = app.MapGroup("/api/workspaces").WithTags("Workspaces");
        workspaces.MapGet("/", (IApplicationService service, CancellationToken ct) => TypedResults.Ok(service.ListWorkspaces(ct)))
            .WithName("ListWorkspaces").WithSummary("List persisted workspaces.");
        workspaces.MapPost("/", (CreateWorkspaceRequest request, IApplicationService service, CancellationToken ct) =>
        {
            var workspace = service.CreateWorkspace(request, ct);
            return TypedResults.Created($"/api/workspaces/{workspace.Id}", workspace);
        }).WithName("CreateWorkspace").WithSummary("Create a workspace without opening the desktop app.").ProducesValidationProblem();
        workspaces.MapGet("/{workspaceId}", (string workspaceId, IApplicationService service, CancellationToken ct) =>
            TypedResults.Ok(service.GetWorkspace(workspaceId, ct)))
            .WithName("GetWorkspace").WithSummary("Get a workspace.").ProducesProblem(404);
        workspaces.MapPut("/{workspaceId}", (string workspaceId, UpdateWorkspaceRequest request, IApplicationService service, CancellationToken ct) =>
            TypedResults.Ok(service.UpdateWorkspace(workspaceId, request, ct)))
            .WithName("UpdateWorkspace").WithSummary("Rename a workspace.").ProducesValidationProblem().ProducesProblem(404);
        workspaces.MapPost("/{workspaceId}/select", (string workspaceId, IApplicationService service, CancellationToken ct) =>
            TypedResults.Ok(service.SelectWorkspace(workspaceId, ct)))
            .WithName("SelectWorkspace").WithSummary("Set the workspace to open on the next desktop launch.").ProducesProblem(404);
        workspaces.MapDelete("/{workspaceId}", async (string workspaceId, IApplicationService service, CancellationToken ct) =>
        {
            await service.DeleteWorkspaceAsync(workspaceId, ct);
            return TypedResults.NoContent();
        }).WithName("DeleteWorkspace").WithSummary("Stop this process's listeners and delete a workspace and all its data.")
            .ProducesProblem(404).ProducesProblem(409);
        workspaces.MapGet("/{workspaceId}/executions", (string workspaceId, IApplicationService service, CancellationToken ct, int limit = 100) =>
            TypedResults.Ok(service.ListExecutions(workspaceId, limit, ct)))
            .WithName("ListExecutions").WithSummary("Read captured agent calls; limit must be between 1 and 1000.")
            .ProducesProblem(400).ProducesProblem(404);

        var studios = workspaces.MapGroup("/{workspaceId}/studios").WithTags("Studios");
        studios.MapGet("/", (string workspaceId, IApplicationService service, CancellationToken ct) =>
            TypedResults.Ok(service.ListStudios(workspaceId, ct)))
            .WithName("ListStudios").WithSummary("List configured studios and their MCP listeners.").ProducesProblem(404);
        studios.MapPost("/", (string workspaceId, CreateStudioRequest request, IApplicationService service, CancellationToken ct) =>
            TypedResults.Created($"/api/workspaces/{workspaceId}/studios/{request.Type}", service.CreateStudio(workspaceId, request, ct)))
            .WithName("CreateStudio").WithSummary("Create an email, database or calendar studio with starter data.")
            .ProducesValidationProblem().ProducesProblem(404).ProducesProblem(409);
        studios.MapGet("/{type}", (string workspaceId, string type, IApplicationService service, CancellationToken ct) =>
            TypedResults.Ok(service.GetStudio(workspaceId, type, ct)))
            .WithName("GetStudio").WithSummary("Get a configured studio and its MCP listener status.").ProducesProblem(400).ProducesProblem(404);
        studios.MapPost("/{type}/start", async (string workspaceId, string type, IApplicationService service, CancellationToken ct) =>
            TypedResults.Ok(await service.StartStudioAsync(workspaceId, type, ct)))
            .WithName("StartStudio").WithSummary("Start a studio MCP listener and return its endpoint.")
            .ProducesProblem(400).ProducesProblem(404).ProducesProblem(409);
        studios.MapPost("/{type}/stop", async (string workspaceId, string type, IApplicationService service, CancellationToken ct) =>
            TypedResults.Ok(await service.StopStudioAsync(workspaceId, type, ct)))
            .WithName("StopStudio").WithSummary("Stop this process's studio MCP listener.")
            .ProducesProblem(400).ProducesProblem(404).ProducesProblem(409);
        studios.MapPost("/{type}/reset", async (string workspaceId, string type, IApplicationService service, CancellationToken ct) =>
        {
            await service.ResetStudioAsync(workspaceId, type, ct);
            return TypedResults.Ok(service.GetStudio(workspaceId, type, ct));
        }).WithName("ResetStudio").WithSummary("Replace a studio's data with starter fixtures; preserve execution history.")
            .ProducesProblem(400).ProducesProblem(404).ProducesProblem(409);
    }
}
