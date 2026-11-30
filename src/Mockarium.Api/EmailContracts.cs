using System.ComponentModel.DataAnnotations;

namespace Mockarium.Api;

/// <summary>Sets the simulated mailbox owner's identity.</summary>
public sealed record SaveEmailProfileRequest
{
    [Required, MaxLength(80)] public required string Name { get; init; }
    [Required, EmailAddress, MaxLength(254)] public required string Email { get; init; }
}

/// <summary>The simulated mailbox owner.</summary>
public sealed record EmailProfileResponse(string Name, string Email);

/// <summary>Creates a custom mailbox folder.</summary>
public sealed record CreateEmailFolderRequest
{
    [Required, MaxLength(40)] public required string Name { get; init; }
}

/// <summary>A mailbox folder.</summary>
public sealed record EmailFolderResponse(string Name);

/// <summary>Creates or replaces a simulated email contact.</summary>
public sealed record SaveEmailContactRequest
{
    [Required, MaxLength(80)] public required string Name { get; init; }
    [Required, EmailAddress, MaxLength(254)] public required string Email { get; init; }
    [MaxLength(120)] public string Company { get; init; } = "";
}

/// <summary>A contact in the simulated mailbox.</summary>
public sealed record EmailContactResponse(string Name, string Email, string Company);

/// <summary>Creates or fully replaces a simulated message without contacting an email provider.</summary>
public sealed record SaveEmailMessageRequest
{
    [Required, MaxLength(40)] public required string Folder { get; init; }
    [Required, MaxLength(80)] public required string FromName { get; init; }
    [Required, EmailAddress, MaxLength(254)] public required string FromEmail { get; init; }
    [Required, EmailAddress, MaxLength(254)] public required string ToEmail { get; init; }
    [Required, MaxLength(300)] public required string Subject { get; init; }
    [Required, MaxLength(20000)] public required string Body { get; init; }
    public required DateTimeOffset SentAt { get; init; }
    [MaxLength(100)] public string? ParentEmailId { get; init; }
}

/// <summary>A persisted simulated message and its reply threading.</summary>
public sealed record EmailMessageResponse(string Id, string WorkspaceId, string Folder, string FromName,
    string FromEmail, string ToEmail, string Subject, string Body, DateTimeOffset SentAt, string? ParentEmailId);
