namespace Mockarium.Api.Services;

public interface IDatabaseSetupService
{
    DatabaseResponse GetDatabase(string workspaceId, CancellationToken cancellationToken);
    DatabaseResponse CreateDatabase(string workspaceId, CreateDatabaseRequest request, CancellationToken cancellationToken);
    DatabaseModelResponse GetModel(string workspaceId, CancellationToken cancellationToken);
    DatabaseModelResponse UpdateModel(string workspaceId, UpdateDatabaseModelRequest request, CancellationToken cancellationToken);
    DatabaseRecordResponse[] ListRecords(string workspaceId, string table, CancellationToken cancellationToken);
    DatabaseRecordResponse GetRecord(string workspaceId, string table, string id, CancellationToken cancellationToken);
    DatabaseRecordResponse SaveRecord(string workspaceId, string table, string? id,
        SaveDatabaseRecordRequest request, CancellationToken cancellationToken);
    void DeleteRecord(string workspaceId, string table, string id, CancellationToken cancellationToken);
    Task<DatabaseResponse> StartAsync(string workspaceId, CancellationToken cancellationToken);
    Task<DatabaseResponse> StopAsync(string workspaceId, CancellationToken cancellationToken);
}
