using Mockarium.Core;
using Mockarium.Core.Storage;

namespace Mockarium.Api.Services;

public sealed class DatabaseSetupService(MockariumStore store, IApplicationService application) : IDatabaseSetupService
{
    public DatabaseResponse GetDatabase(string workspaceId, CancellationToken cancellationToken) =>
        ToResponse(RequireDatabase(workspaceId, cancellationToken));

    public DatabaseResponse CreateDatabase(string workspaceId, CreateDatabaseRequest request, CancellationToken cancellationToken)
    {
        application.GetWorkspace(workspaceId, cancellationToken);
        var server = request.Tables is null
            ? store.AddServer(workspaceId, "database")
            : store.AddDatabase(workspaceId, ToModel(request.Tables));
        return ToResponse(server);
    }

    public DatabaseModelResponse GetModel(string workspaceId, CancellationToken cancellationToken)
    {
        RequireDatabase(workspaceId, cancellationToken);
        return ToResponse(store.GetDatabaseModel(workspaceId)
            ?? throw new InvalidOperationException("The database model is missing."));
    }

    public DatabaseModelResponse UpdateModel(string workspaceId, UpdateDatabaseModelRequest request, CancellationToken cancellationToken)
    {
        RequireDatabase(workspaceId, cancellationToken);
        return ToResponse(store.SaveDatabaseModel(workspaceId, ToModel(request.Tables)));
    }

    public DatabaseRecordResponse[] ListRecords(string workspaceId, string table, CancellationToken cancellationToken)
    {
        RequireTable(workspaceId, table, cancellationToken);
        return store.GetDatabaseRecords(workspaceId, table).Select(ToResponse).ToArray();
    }

    public DatabaseRecordResponse GetRecord(string workspaceId, string table, string id, CancellationToken cancellationToken)
    {
        RequireTable(workspaceId, table, cancellationToken);
        return ToResponse(store.GetDatabaseRecords(workspaceId, table).SingleOrDefault(record => record.Id == id)
            ?? throw new KeyNotFoundException("Record not found."));
    }

    public DatabaseRecordResponse SaveRecord(string workspaceId, string table, string? id,
        SaveDatabaseRecordRequest request, CancellationToken cancellationToken)
    {
        RequireTable(workspaceId, table, cancellationToken);
        var expected = id is null ? null : store.GetDatabaseRecords(workspaceId, table)
            .SingleOrDefault(record => record.Id == id) ?? throw new KeyNotFoundException("Record not found.");
        return ToResponse(store.SaveDatabaseRecord(workspaceId, table, id, request.Values, expected));
    }

    public void DeleteRecord(string workspaceId, string table, string id, CancellationToken cancellationToken)
    {
        RequireTable(workspaceId, table, cancellationToken);
        var expected = store.GetDatabaseRecords(workspaceId, table).SingleOrDefault(record => record.Id == id)
            ?? throw new KeyNotFoundException("Record not found.");
        store.DeleteDatabaseRecord(workspaceId, table, id, expected);
    }

    public async Task<DatabaseResponse> StartAsync(string workspaceId, CancellationToken cancellationToken)
    {
        return ToResponse(await application.StartStudioAsync(workspaceId, "database", cancellationToken));
    }

    public async Task<DatabaseResponse> StopAsync(string workspaceId, CancellationToken cancellationToken)
    {
        return ToResponse(await application.StopStudioAsync(workspaceId, "database", cancellationToken));
    }

    private StudioResponse RequireDatabase(string workspaceId, CancellationToken cancellationToken) =>
        application.GetStudio(workspaceId, "database", cancellationToken);

    private void RequireTable(string workspaceId, string table, CancellationToken cancellationToken)
    {
        RequireDatabase(workspaceId, cancellationToken);
        if (store.GetDatabaseModel(workspaceId)?.Tables.Any(candidate => candidate.Name == table) != true)
            throw new KeyNotFoundException("Table not found.");
    }

    private static DatabaseModel ToModel(DatabaseTableDto[] tables)
    {
        if (tables.Any(table => table is null || table.Fields is null || table.Fields.Any(field => field is null)))
            throw new ArgumentException("Tables and fields cannot be null.");
        return new DatabaseModel(tables.Select(table => new DatabaseTable(table.Id, table.Name, table.Label,
            table.Fields.Select(field => new DatabaseField(field.Id, field.Name, field.Label,
                field.Type, field.Required, field.RelationTo)).ToArray())).ToArray());
    }

    private static DatabaseResponse ToResponse(MockServer server) =>
        new(server.Id, server.WorkspaceId, server.Running, server.Endpoint);

    private static DatabaseResponse ToResponse(StudioResponse server) =>
        new(server.ServerId, server.WorkspaceId, server.Running, server.Endpoint);
    private static DatabaseRecordResponse ToResponse(DatabaseRecord record) => new(record.Id, record.Values);

    private static DatabaseModelResponse ToResponse(DatabaseModel model) => new(model.Tables.Select(table =>
        new DatabaseTableDto
        {
            Id = table.Id, Name = table.Name, Label = table.Label,
            Fields = table.Fields.Select(field => new DatabaseFieldDto
            {
                Id = field.Id, Name = field.Name, Label = field.Label, Type = field.Type,
                Required = field.Required, RelationTo = field.RelationTo
            }).ToArray()
        }).ToArray());
}
