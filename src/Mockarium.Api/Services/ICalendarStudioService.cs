namespace Mockarium.Api.Services;

public interface ICalendarStudioService
{
    CalendarStateResponse GetCalendar(string workspaceId, CancellationToken ct);
    CalendarProfileResponse GetProfile(string workspaceId, CancellationToken ct);
    CalendarProfileResponse SaveProfile(string workspaceId, SaveCalendarProfileRequest request, CancellationToken ct);
    CalendarPersonResponse[] ListPeople(string workspaceId, CancellationToken ct);
    CalendarPersonResponse GetPerson(string workspaceId, string id, CancellationToken ct);
    CalendarPersonResponse SavePerson(string workspaceId, string? id, SaveCalendarPersonRequest request, CancellationToken ct);
    void DeletePerson(string workspaceId, string id, CancellationToken ct);
    CalendarEventResponse[] ListEvents(string workspaceId, DateTimeOffset? from, DateTimeOffset? to, string? query,
        string? participant, bool includeCancelled, CancellationToken ct);
    CalendarEventResponse GetEvent(string workspaceId, string id, CancellationToken ct);
    CalendarEventResponse SaveEvent(string workspaceId, string? id, SaveCalendarEventRequest request, CancellationToken ct);
    void DeleteEvent(string workspaceId, string id, CancellationToken ct);
}
