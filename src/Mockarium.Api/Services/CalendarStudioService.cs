using Mockarium.Core;
using Mockarium.Core.Storage;

namespace Mockarium.Api.Services;

public sealed class CalendarStudioService(MockariumStore store, IApplicationService application) : ICalendarStudioService
{
    public CalendarStateResponse GetCalendar(string workspaceId, CancellationToken ct) =>
        new(GetProfile(workspaceId, ct), ListPeople(workspaceId, ct),
            ListEvents(workspaceId, null, null, null, null, true, ct));

    public CalendarProfileResponse GetProfile(string workspaceId, CancellationToken ct)
    {
        RequireStudio(workspaceId, ct);
        return ToResponse(store.GetCalendarProfile(workspaceId));
    }

    public CalendarProfileResponse SaveProfile(string workspaceId, SaveCalendarProfileRequest request, CancellationToken ct)
    {
        RequireStudio(workspaceId, ct);
        return ToResponse(store.SaveCalendarProfile(workspaceId, new CalendarProfile(request.Name, request.Email,
            request.TimeZone, request.WorkStart, request.WorkEnd, request.CurrentTime.ToString("O"))));
    }

    public CalendarPersonResponse[] ListPeople(string workspaceId, CancellationToken ct)
    {
        RequireStudio(workspaceId, ct);
        return store.ListCalendarPeople(workspaceId).Select(ToResponse).ToArray();
    }

    public CalendarPersonResponse GetPerson(string workspaceId, string id, CancellationToken ct) =>
        ListPeople(workspaceId, ct).SingleOrDefault(person => person.Id == id)
        ?? throw new KeyNotFoundException("Person not found.");

    public CalendarPersonResponse SavePerson(string workspaceId, string? id, SaveCalendarPersonRequest request, CancellationToken ct)
    {
        RequireStudio(workspaceId, ct);
        if (id is not null) GetPerson(workspaceId, id, ct);
        return ToResponse(store.SaveCalendarPerson(workspaceId, id, new CalendarPersonInput(
            request.Name, request.Email, request.Company, request.TimeZone, request.WorkStart, request.WorkEnd)));
    }

    public void DeletePerson(string workspaceId, string id, CancellationToken ct)
    {
        GetPerson(workspaceId, id, ct);
        store.DeleteCalendarPerson(workspaceId, id);
    }

    public CalendarEventResponse[] ListEvents(string workspaceId, DateTimeOffset? from, DateTimeOffset? to, string? query,
        string? participant, bool includeCancelled, CancellationToken ct)
    {
        RequireStudio(workspaceId, ct);
        if (from is not null && to is not null && from >= to)
            throw new ArgumentException("End must be after start.");
        if (query?.Length > 250 || participant?.Length > 254)
            throw new ArgumentException("Calendar search is too long.");
        return store.ListCalendarEvents(workspaceId, from?.ToString("O"), to?.ToString("O"), query, participant, includeCancelled)
            .Select(ToResponse).ToArray();
    }

    public CalendarEventResponse GetEvent(string workspaceId, string id, CancellationToken ct)
    {
        RequireStudio(workspaceId, ct);
        return ToResponse(store.GetCalendarEvent(workspaceId, id) ?? throw new KeyNotFoundException("Event not found."));
    }

    public CalendarEventResponse SaveEvent(string workspaceId, string? id, SaveCalendarEventRequest request, CancellationToken ct)
    {
        RequireStudio(workspaceId, ct);
        var expected = id is null ? null : store.GetCalendarEvent(workspaceId, id)
            ?? throw new KeyNotFoundException("Event not found.");
        if (request.Attendees.Any(attendee => attendee is null))
            throw new ArgumentException("Attendees cannot be null.");
        return ToResponse(store.SaveCalendarEvent(workspaceId, id, new CalendarEventInput(request.Title,
            request.Description, request.Location, request.StartAt.ToString("O"), request.EndAt.ToString("O"),
            request.OrganizerEmail, request.Attendees.Select(attendee => new CalendarAttendee(attendee.Email, attendee.Response)).ToArray(),
            request.Status), expected: expected));
    }

    public void DeleteEvent(string workspaceId, string id, CancellationToken ct)
    {
        RequireStudio(workspaceId, ct);
        var expected = store.GetCalendarEvent(workspaceId, id) ?? throw new KeyNotFoundException("Event not found.");
        store.DeleteCalendarEvent(workspaceId, id, expected);
    }

    private void RequireStudio(string workspaceId, CancellationToken ct) => application.GetStudio(workspaceId, "calendar", ct);
    private static CalendarProfileResponse ToResponse(CalendarProfile profile) => new(profile.Name, profile.Email,
        profile.TimeZone, profile.WorkStart, profile.WorkEnd, ApplicationService.ParseInstant(profile.CurrentTime));
    private static CalendarPersonResponse ToResponse(CalendarPerson person) => new(person.Id, person.Name, person.Email,
        person.Company, person.TimeZone, person.WorkStart, person.WorkEnd);
    private static CalendarEventResponse ToResponse(CalendarEvent item) => new(item.Id, item.Title, item.Description,
        item.Location, ApplicationService.ParseInstant(item.StartAt), ApplicationService.ParseInstant(item.EndAt),
        item.OrganizerEmail, item.Attendees.Select(attendee => new CalendarAttendeeDto
        {
            Email = attendee.Email, Response = attendee.Response
        }).ToArray(), item.Status, ApplicationService.ParseInstant(item.UpdatedAt), item.UpdatedBy);
}
