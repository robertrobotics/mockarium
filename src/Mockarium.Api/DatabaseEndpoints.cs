using Mockarium.Api.Services;

namespace Mockarium.Api;

public static class DatabaseEndpoints
{
    public static void MapDatabaseSetup(this WebApplication app)
    {
        var database = app.MapGroup("/api/workspaces/{workspaceId}/database").WithTags("Database setup");
        database.MapGet("/", (string workspaceId, IDatabaseSetupService service, CancellationToken ct) =>
            TypedResults.Ok(service.GetDatabase(workspaceId, ct)))
            .WithName("GetDatabase").WithSummary("Get database configuration and MCP listener status.").ProducesProblem(404);
        database.MapPost("/", (string workspaceId, CreateDatabaseRequest request, IDatabaseSetupService service, CancellationToken ct) =>
            TypedResults.Created($"/api/workspaces/{workspaceId}/database", service.CreateDatabase(workspaceId, request, ct)))
            .WithName("CreateDatabase").WithSummary("Create a custom empty database or starter data.")
            .WithDescription("Supply tables for a custom schema, or an empty object for starter data. One database per workspace.")
            .ProducesValidationProblem().ProducesProblem(404).ProducesProblem(409);
        database.MapGet("/model", (string workspaceId, IDatabaseSetupService service, CancellationToken ct) =>
            TypedResults.Ok(service.GetModel(workspaceId, ct)))
            .WithName("GetDatabaseModel").WithSummary("Get the database schema.").ProducesProblem(404);
        database.MapPut("/model", (string workspaceId, UpdateDatabaseModelRequest request, IDatabaseSetupService service, CancellationToken ct) =>
            TypedResults.Ok(service.UpdateModel(workspaceId, request, ct)))
            .WithName("UpdateDatabaseModel").WithSummary("Replace the schema without discarding existing records.")
            .WithDescription("Existing record validation and relationship constraints apply; tables with records cannot be removed.")
            .ProducesValidationProblem().ProducesProblem(404).ProducesProblem(409);
        database.MapPost("/start", async (string workspaceId, IDatabaseSetupService service, CancellationToken ct) =>
            TypedResults.Ok(await service.StartAsync(workspaceId, ct)))
            .WithName("StartDatabase").WithSummary("Start the database MCP listener and return its endpoint.")
            .ProducesProblem(404).ProducesProblem(409);
        database.MapPost("/stop", async (string workspaceId, IDatabaseSetupService service, CancellationToken ct) =>
            TypedResults.Ok(await service.StopAsync(workspaceId, ct)))
            .WithName("StopDatabase").WithSummary("Stop this process's database MCP listener.")
            .ProducesProblem(404).ProducesProblem(409);

        var records = database.MapGroup("/tables/{table}/records").WithTags("Database records");
        records.MapGet("/", (string workspaceId, string table, IDatabaseSetupService service, CancellationToken ct) =>
            TypedResults.Ok(service.ListRecords(workspaceId, table, ct)))
            .WithName("ListDatabaseRecords").WithSummary("List a table's records (at most 500).").ProducesProblem(404);
        records.MapGet("/{id}", (string workspaceId, string table, string id, IDatabaseSetupService service, CancellationToken ct) =>
            TypedResults.Ok(service.GetRecord(workspaceId, table, id, ct)))
            .WithName("GetDatabaseRecord").WithSummary("Get a record by ID.").ProducesProblem(404);
        records.MapPost("/", (string workspaceId, string table, SaveDatabaseRecordRequest request, IDatabaseSetupService service, CancellationToken ct) =>
        {
            var record = service.SaveRecord(workspaceId, table, null, request, ct);
            return TypedResults.Created($"/api/workspaces/{workspaceId}/database/tables/{table}/records/{record.Id}", record);
        }).WithName("CreateDatabaseRecord").WithSummary("Create a validated record with a generated ID.")
            .WithDescription("Create relation targets first, then use their returned IDs in relation fields.")
            .ProducesValidationProblem().ProducesProblem(404).ProducesProblem(409);
        records.MapPut("/{id}", (string workspaceId, string table, string id, SaveDatabaseRecordRequest request,
            IDatabaseSetupService service, CancellationToken ct) =>
            TypedResults.Ok(service.SaveRecord(workspaceId, table, id, request, ct)))
            .WithName("UpdateDatabaseRecord").WithSummary("Replace all values of an existing record.")
            .ProducesValidationProblem().ProducesProblem(404).ProducesProblem(409);
        records.MapDelete("/{id}", (string workspaceId, string table, string id, IDatabaseSetupService service, CancellationToken ct) =>
        {
            service.DeleteRecord(workspaceId, table, id, ct);
            return TypedResults.NoContent();
        }).WithName("DeleteDatabaseRecord").WithSummary("Delete an unreferenced record.")
            .ProducesProblem(404).ProducesProblem(409);
    }
}
