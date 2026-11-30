using System.ComponentModel.DataAnnotations;

namespace Mockarium.Api;

/// <summary>Replaces the calendar owner, time zone, working hours and simulated clock.</summary>
public sealed record SaveCalendarProfileRequest
{
    [Required, MaxLength(80)] public required string Name { get; init; }
    [Required, EmailAddress, MaxLength(254)] public required string Email { get; init; }
    [Required, MaxLength(100)] public required string TimeZone { get; init; }
    [Required] public required string WorkStart { get; init; }
    [Required] public required string WorkEnd { get; init; }
    public required DateTimeOffset CurrentTime { get; init; }
}

/// <summary>The calendar owner, working hours and simulated clock.</summary>
public sealed record CalendarProfileResponse(string Name, string Email, string TimeZone,
    string WorkStart, string WorkEnd, DateTimeOffset CurrentTime);

/// <summary>Creates or fully replaces a calendar participant.</summary>
public sealed record SaveCalendarPersonRequest
{
    [Required, MaxLength(80)] public required string Name { get; init; }
    [Required, EmailAddress, MaxLength(254)] public required string Email { get; init; }
    [MaxLength(120)] public string Company { get; init; } = "";
    [Required, MaxLength(100)] public required string TimeZone { get; init; }
    [Required] public required string WorkStart { get; init; }
    [Required] public required string WorkEnd { get; init; }
}

/// <summary>A calendar participant and their working hours.</summary>
public sealed record CalendarPersonResponse(string Id, string Name, string Email, string Company,
    string TimeZone, string WorkStart, string WorkEnd);

/// <summary>A simulated invitation response: needsAction, accepted, declined or tentative.</summary>
public sealed record CalendarAttendeeDto
{
    [Required, EmailAddress, MaxLength(254)] public required string Email { get; init; }
    [Required, RegularExpression("^(needsAction|accepted|declined|tentative)$")]
    public required string Response { get; init; }
}

/// <summary>Creates or fully replaces a simulated calendar event. No real invitations are sent.</summary>
public sealed record SaveCalendarEventRequest
{
    [Required, MaxLength(200)] public required string Title { get; init; }
    [MaxLength(5000)] public string Description { get; init; } = "";
    [MaxLength(200)] public string Location { get; init; } = "";
    public required DateTimeOffset StartAt { get; init; }
    public required DateTimeOffset EndAt { get; init; }
    [Required, EmailAddress, MaxLength(254)] public required string OrganizerEmail { get; init; }
    [Required, MaxLength(50)] public CalendarAttendeeDto[] Attendees { get; init; } = [];
    [Required, RegularExpression("^(confirmed|cancelled)$")] public string Status { get; init; } = "confirmed";
}

/// <summary>A simulated calendar event with audit information.</summary>
public sealed record CalendarEventResponse(string Id, string Title, string Description, string Location,
    DateTimeOffset StartAt, DateTimeOffset EndAt, string OrganizerEmail, CalendarAttendeeDto[] Attendees,
    string Status, DateTimeOffset UpdatedAt, string UpdatedBy);

/// <summary>The complete simulated calendar, including cancelled events.</summary>
public sealed record CalendarStateResponse(CalendarProfileResponse Profile, CalendarPersonResponse[] People,
    CalendarEventResponse[] Events);
