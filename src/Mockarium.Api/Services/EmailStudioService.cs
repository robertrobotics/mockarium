using Mockarium.Core;
using Mockarium.Core.Storage;

namespace Mockarium.Api.Services;

public sealed class EmailStudioService(MockariumStore store, IApplicationService application) : IEmailStudioService
{
    public EmailProfileResponse GetProfile(string workspaceId, CancellationToken ct)
    {
        RequireStudio(workspaceId, ct);
        return ToResponse(store.GetEmailProfile(workspaceId));
    }

    public EmailProfileResponse SaveProfile(string workspaceId, SaveEmailProfileRequest request, CancellationToken ct)
    {
        RequireStudio(workspaceId, ct);
        return ToResponse(store.SaveEmailProfile(workspaceId, new EmailProfile(request.Name, request.Email)));
    }

    public EmailFolderResponse[] ListFolders(string workspaceId, CancellationToken ct)
    {
        RequireStudio(workspaceId, ct);
        return store.ListEmailFolders(workspaceId).Select(name => new EmailFolderResponse(name)).ToArray();
    }

    public EmailFolderResponse GetFolder(string workspaceId, string name, CancellationToken ct) =>
        ListFolders(workspaceId, ct).SingleOrDefault(folder => folder.Name == name)
        ?? throw new KeyNotFoundException("Folder not found.");

    public EmailFolderResponse CreateFolder(string workspaceId, CreateEmailFolderRequest request, CancellationToken ct)
    {
        RequireStudio(workspaceId, ct);
        var folders = store.AddEmailFolder(workspaceId, request.Name);
        return new EmailFolderResponse(folders.Single(name => name == request.Name.Trim()));
    }

    public void DeleteFolder(string workspaceId, string name, CancellationToken ct)
    {
        GetFolder(workspaceId, name, ct);
        store.DeleteEmailFolder(workspaceId, name);
    }

    public EmailContactResponse[] ListContacts(string workspaceId, string? query, CancellationToken ct)
    {
        RequireStudio(workspaceId, ct);
        if (query?.Length > 250) throw new ArgumentException("Contact search is too long.");
        return store.ListEmailContacts(workspaceId, query).Select(ToResponse).ToArray();
    }

    public EmailContactResponse GetContact(string workspaceId, string email, CancellationToken ct) =>
        ListContacts(workspaceId, null, ct).SingleOrDefault(contact => contact.Email == email)
        ?? throw new KeyNotFoundException("Contact not found.");

    public EmailContactResponse SaveContact(string workspaceId, string? email, SaveEmailContactRequest request, CancellationToken ct)
    {
        RequireStudio(workspaceId, ct);
        if (email is not null) GetContact(workspaceId, email, ct);
        var contacts = store.SaveEmailContact(workspaceId, email, new EmailContact(request.Name, request.Email, request.Company));
        return ToResponse(contacts.Single(contact => contact.Email == request.Email.Trim()));
    }

    public void DeleteContact(string workspaceId, string email, CancellationToken ct)
    {
        GetContact(workspaceId, email, ct);
        store.DeleteEmailContact(workspaceId, email);
    }

    public EmailMessageResponse[] ListMessages(string workspaceId, string? query, string? folder, int limit, CancellationToken ct)
    {
        RequireStudio(workspaceId, ct);
        return store.SearchEmails(workspaceId, query, folder, limit).Select(ToResponse).ToArray();
    }

    public EmailMessageResponse GetMessage(string workspaceId, string id, CancellationToken ct)
    {
        RequireStudio(workspaceId, ct);
        return ToResponse(store.GetEmail(workspaceId, id) ?? throw new KeyNotFoundException("Message not found."));
    }

    public EmailMessageResponse SaveMessage(string workspaceId, string? id, SaveEmailMessageRequest request, CancellationToken ct)
    {
        RequireStudio(workspaceId, ct);
        if (id is not null) GetMessage(workspaceId, id, ct);
        return ToResponse(store.SaveEmail(workspaceId, id, new EmailMessageInput(request.Folder, request.FromName,
            request.FromEmail, request.ToEmail, request.Subject, request.Body, request.SentAt.ToString("O"), request.ParentEmailId)));
    }

    public void DeleteMessage(string workspaceId, string id, CancellationToken ct)
    {
        GetMessage(workspaceId, id, ct);
        store.DeleteEmail(workspaceId, id);
    }

    private void RequireStudio(string workspaceId, CancellationToken ct) => application.GetStudio(workspaceId, "email", ct);
    private static EmailProfileResponse ToResponse(EmailProfile profile) => new(profile.Name, profile.Email);
    private static EmailContactResponse ToResponse(EmailContact contact) => new(contact.Name, contact.Email, contact.Company);
    private static EmailMessageResponse ToResponse(EmailMessage message) => new(message.Id, message.WorkspaceId,
        message.Folder, message.FromName, message.FromEmail, message.ToEmail, message.Subject, message.Body,
        ApplicationService.ParseInstant(message.SentAt), message.ParentEmailId);
}
