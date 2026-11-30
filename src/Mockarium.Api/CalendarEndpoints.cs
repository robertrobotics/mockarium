using Mockarium.Api.Services;

namespace Mockarium.Api;

public static class CalendarEndpoints
{
    public static void MapCalendar(this WebApplication app)
    {
        var calendar = app.MapGroup("/api/workspaces/{workspaceId}/calendar").WithTags("Calendar");
        calendar.MapGet("/", (string workspaceId, ICalendarStudioService service, CancellationToken ct) =>
            TypedResults.Ok(service.GetCalendar(workspaceId, ct)))
            .WithName("GetCalendar").WithSummary("Get the complete calendar, including cancelled events.").ProducesProblem(404);
        calendar.MapGet("/profile", (string workspaceId, ICalendarStudioService service, CancellationToken ct) =>
            TypedResults.Ok(service.GetProfile(workspaceId, ct)))
            .WithName("GetCalendarProfile").WithSummary("Get the calendar owner, time zone, working hours and clock.").ProducesProblem(404);
        calendar.MapPut("/profile", (string workspaceId, SaveCalendarProfileRequest request, ICalendarStudioService service, CancellationToken ct) =>
            TypedResults.Ok(service.SaveProfile(workspaceId, request, ct)))
            .WithName("UpdateCalendarProfile").WithSummary("Replace calendar owner, working hours and simulated clock.")
            .WithDescription("Email address changes update existing event participants. Working hours use HH:mm; time zones use IANA names.")
            .ProducesValidationProblem().ProducesProblem(404).ProducesProblem(409);

        var people = calendar.MapGroup("/people");
        people.MapGet("/", (string workspaceId, ICalendarStudioService service, CancellationToken ct) =>
            TypedResults.Ok(service.ListPeople(workspaceId, ct)))
            .WithName("ListCalendarPeople").WithSummary("List calendar participants.").ProducesProblem(404);
        people.MapGet("/{id}", (string workspaceId, string id, ICalendarStudioService service, CancellationToken ct) =>
            TypedResults.Ok(service.GetPerson(workspaceId, id, ct)))
            .WithName("GetCalendarPerson").WithSummary("Get a calendar participant.").ProducesProblem(404);
        people.MapPost("/", (string workspaceId, SaveCalendarPersonRequest request, ICalendarStudioService service, CancellationToken ct) =>
        {
            var person = service.SavePerson(workspaceId, null, request, ct);
            return TypedResults.Created($"/api/workspaces/{workspaceId}/calendar/people/{person.Id}", person);
        }).WithName("CreateCalendarPerson").WithSummary("Create a participant with time zone and working hours.")
            .ProducesValidationProblem().ProducesProblem(404).ProducesProblem(409);
        people.MapPut("/{id}", (string workspaceId, string id, SaveCalendarPersonRequest request, ICalendarStudioService service, CancellationToken ct) =>
            TypedResults.Ok(service.SavePerson(workspaceId, id, request, ct)))
            .WithName("UpdateCalendarPerson").WithSummary("Replace a participant and update their email in events.")
            .ProducesValidationProblem().ProducesProblem(404).ProducesProblem(409);
        people.MapDelete("/{id}", (string workspaceId, string id, ICalendarStudioService service, CancellationToken ct) =>
        {
            service.DeletePerson(workspaceId, id, ct);
            return TypedResults.NoContent();
        }).WithName("DeleteCalendarPerson").WithSummary("Delete a participant who organizes no events; remove their invitations.")
            .ProducesProblem(404).ProducesProblem(409);

        var events = calendar.MapGroup("/events");
        events.MapGet("/", (string workspaceId, ICalendarStudioService service, CancellationToken ct, DateTimeOffset? from = null,
            DateTimeOffset? to = null, string? query = null, string? participant = null, bool includeCancelled = false) =>
            TypedResults.Ok(service.ListEvents(workspaceId, from, to, query, participant, includeCancelled, ct)))
            .WithName("ListCalendarEvents").WithSummary("Search calendar events by overlapping interval, text or participant.")
            .ProducesProblem(400).ProducesProblem(404);
        events.MapGet("/{id}", (string workspaceId, string id, ICalendarStudioService service, CancellationToken ct) =>
            TypedResults.Ok(service.GetEvent(workspaceId, id, ct)))
            .WithName("GetCalendarEvent").WithSummary("Get a calendar event, including cancelled events.").ProducesProblem(404);
        events.MapPost("/", (string workspaceId, SaveCalendarEventRequest request, ICalendarStudioService service, CancellationToken ct) =>
        {
            var item = service.SaveEvent(workspaceId, null, request, ct);
            return TypedResults.Created($"/api/workspaces/{workspaceId}/calendar/events/{item.Id}", item);
        }).WithName("CreateCalendarEvent").WithSummary("Create a simulated event with invitation responses.")
            .WithDescription("No real invitations are sent. Events must end after they start and last at most 14 days.")
            .ProducesValidationProblem().ProducesProblem(404).ProducesProblem(409);
        events.MapPut("/{id}", (string workspaceId, string id, SaveCalendarEventRequest request, ICalendarStudioService service, CancellationToken ct) =>
            TypedResults.Ok(service.SaveEvent(workspaceId, id, request, ct)))
            .WithName("UpdateCalendarEvent").WithSummary("Replace all fields and invitation responses of an event.")
            .ProducesValidationProblem().ProducesProblem(404).ProducesProblem(409);
        events.MapDelete("/{id}", (string workspaceId, string id, ICalendarStudioService service, CancellationToken ct) =>
        {
            service.DeleteEvent(workspaceId, id, ct);
            return TypedResults.NoContent();
        }).WithName("DeleteCalendarEvent").WithSummary("Delete a simulated calendar event.").ProducesProblem(404).ProducesProblem(409);
    }
}
