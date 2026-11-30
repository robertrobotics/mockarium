namespace Mockarium.Api.Services;

public interface IEmailStudioService
{
    EmailProfileResponse GetProfile(string workspaceId, CancellationToken ct);
    EmailProfileResponse SaveProfile(string workspaceId, SaveEmailProfileRequest request, CancellationToken ct);
    EmailFolderResponse[] ListFolders(string workspaceId, CancellationToken ct);
    EmailFolderResponse GetFolder(string workspaceId, string name, CancellationToken ct);
    EmailFolderResponse CreateFolder(string workspaceId, CreateEmailFolderRequest request, CancellationToken ct);
    void DeleteFolder(string workspaceId, string name, CancellationToken ct);
    EmailContactResponse[] ListContacts(string workspaceId, string? query, CancellationToken ct);
    EmailContactResponse GetContact(string workspaceId, string email, CancellationToken ct);
    EmailContactResponse SaveContact(string workspaceId, string? email, SaveEmailContactRequest request, CancellationToken ct);
    void DeleteContact(string workspaceId, string email, CancellationToken ct);
    EmailMessageResponse[] ListMessages(string workspaceId, string? query, string? folder, int limit, CancellationToken ct);
    EmailMessageResponse GetMessage(string workspaceId, string id, CancellationToken ct);
    EmailMessageResponse SaveMessage(string workspaceId, string? id, SaveEmailMessageRequest request, CancellationToken ct);
    void DeleteMessage(string workspaceId, string id, CancellationToken ct);
}
