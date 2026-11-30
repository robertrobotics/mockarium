using Mockarium.Api.Services;

namespace Mockarium.Api;

public static class EmailEndpoints
{
    public static void MapEmail(this WebApplication app)
    {
        var email = app.MapGroup("/api/workspaces/{workspaceId}/email").WithTags("Email");
        email.MapGet("/profile", (string workspaceId, IEmailStudioService service, CancellationToken ct) =>
            TypedResults.Ok(service.GetProfile(workspaceId, ct)))
            .WithName("GetEmailProfile").WithSummary("Get the simulated mailbox owner.").ProducesProblem(404);
        email.MapPut("/profile", (string workspaceId, SaveEmailProfileRequest request, IEmailStudioService service, CancellationToken ct) =>
            TypedResults.Ok(service.SaveProfile(workspaceId, request, ct)))
            .WithName("UpdateEmailProfile").WithSummary("Replace the simulated mailbox owner's identity.")
            .ProducesValidationProblem().ProducesProblem(404);

        var folders = email.MapGroup("/folders");
        folders.MapGet("/", (string workspaceId, IEmailStudioService service, CancellationToken ct) =>
            TypedResults.Ok(service.ListFolders(workspaceId, ct)))
            .WithName("ListEmailFolders").WithSummary("List standard and custom mailbox folders.").ProducesProblem(404);
        folders.MapGet("/by-name", (string workspaceId, string name, IEmailStudioService service, CancellationToken ct) =>
            TypedResults.Ok(service.GetFolder(workspaceId, name, ct)))
            .WithName("GetEmailFolder").WithSummary("Get a mailbox folder.").ProducesProblem(404);
        folders.MapPost("/", (string workspaceId, CreateEmailFolderRequest request, IEmailStudioService service, CancellationToken ct) =>
        {
            var folder = service.CreateFolder(workspaceId, request, ct);
            return TypedResults.Created($"/api/workspaces/{workspaceId}/email/folders/by-name?name={Uri.EscapeDataString(folder.Name)}", folder);
        }).WithName("CreateEmailFolder").WithSummary("Create a custom mailbox folder.")
            .ProducesValidationProblem().ProducesProblem(404).ProducesProblem(409);
        folders.MapDelete("/by-name", (string workspaceId, string name, IEmailStudioService service, CancellationToken ct) =>
        {
            service.DeleteFolder(workspaceId, name, ct);
            return TypedResults.NoContent();
        }).WithName("DeleteEmailFolder").WithSummary("Delete an empty custom folder; standard folders cannot be deleted.")
            .ProducesProblem(404).ProducesProblem(409);

        var contacts = email.MapGroup("/contacts");
        contacts.MapGet("/", (string workspaceId, IEmailStudioService service, CancellationToken ct, string? query = null) =>
            TypedResults.Ok(service.ListContacts(workspaceId, query, ct)))
            .WithName("ListEmailContacts").WithSummary("Search mailbox contacts by name, email or company.").ProducesProblem(400).ProducesProblem(404);
        contacts.MapGet("/by-email", (string workspaceId, string email, IEmailStudioService service, CancellationToken ct) =>
            TypedResults.Ok(service.GetContact(workspaceId, email, ct)))
            .WithName("GetEmailContact").WithSummary("Get a contact by email address.").ProducesProblem(404);
        contacts.MapPost("/", (string workspaceId, SaveEmailContactRequest request, IEmailStudioService service, CancellationToken ct) =>
        {
            var contact = service.SaveContact(workspaceId, null, request, ct);
            return TypedResults.Created($"/api/workspaces/{workspaceId}/email/contacts/by-email?email={Uri.EscapeDataString(contact.Email)}", contact);
        }).WithName("CreateEmailContact").WithSummary("Create a mailbox contact.")
            .ProducesValidationProblem().ProducesProblem(404).ProducesProblem(409);
        contacts.MapPut("/by-email", (string workspaceId, string email, SaveEmailContactRequest request, IEmailStudioService service, CancellationToken ct) =>
            TypedResults.Ok(service.SaveContact(workspaceId, email, request, ct)))
            .WithName("UpdateEmailContact").WithSummary("Replace an existing contact, including its email address.")
            .ProducesValidationProblem().ProducesProblem(404).ProducesProblem(409);
        contacts.MapDelete("/by-email", (string workspaceId, string email, IEmailStudioService service, CancellationToken ct) =>
        {
            service.DeleteContact(workspaceId, email, ct);
            return TypedResults.NoContent();
        }).WithName("DeleteEmailContact").WithSummary("Delete a mailbox contact.").ProducesProblem(404);

        var messages = email.MapGroup("/messages");
        messages.MapGet("/", (string workspaceId, IEmailStudioService service, CancellationToken ct,
            string? query = null, string? folder = null, int limit = 100) =>
            TypedResults.Ok(service.ListMessages(workspaceId, query, folder, limit, ct)))
            .WithName("ListEmailMessages").WithSummary("Search simulated messages by text and folder; limit is 1 to 100.")
            .ProducesProblem(400).ProducesProblem(404);
        messages.MapGet("/{id}", (string workspaceId, string id, IEmailStudioService service, CancellationToken ct) =>
            TypedResults.Ok(service.GetMessage(workspaceId, id, ct)))
            .WithName("GetEmailMessage").WithSummary("Get a simulated message.").ProducesProblem(404);
        messages.MapPost("/", (string workspaceId, SaveEmailMessageRequest request, IEmailStudioService service, CancellationToken ct) =>
        {
            var message = service.SaveMessage(workspaceId, null, request, ct);
            return TypedResults.Created($"/api/workspaces/{workspaceId}/email/messages/{message.Id}", message);
        }).WithName("CreateEmailMessage").WithSummary("Create a simulated message in an existing folder.")
            .WithDescription("No real email is sent. ParentEmailId optionally links to an existing simulated message.")
            .ProducesValidationProblem().ProducesProblem(404).ProducesProblem(409);
        messages.MapPut("/{id}", (string workspaceId, string id, SaveEmailMessageRequest request, IEmailStudioService service, CancellationToken ct) =>
            TypedResults.Ok(service.SaveMessage(workspaceId, id, request, ct)))
            .WithName("UpdateEmailMessage").WithSummary("Replace all fields of an existing simulated message.")
            .ProducesValidationProblem().ProducesProblem(404).ProducesProblem(409);
        messages.MapDelete("/{id}", (string workspaceId, string id, IEmailStudioService service, CancellationToken ct) =>
        {
            service.DeleteMessage(workspaceId, id, ct);
            return TypedResults.NoContent();
        }).WithName("DeleteEmailMessage").WithSummary("Delete a simulated message and detach its replies.").ProducesProblem(404);
    }
}
