using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Client;
using Mockarium.Api;
using Mockarium.Core.Storage;

namespace Mockarium.Tests;

public sealed class ApplicationApiTests
{
    private static readonly CreateDatabaseRequest CustomDatabase = new()
    {
        Tables =
        [
            new()
            {
                Id = "companies", Name = "companies", Label = "Companies",
                Fields = [new() { Id = "name", Name = "name", Label = "Name", Type = "text", Required = true }]
            },
            new()
            {
                Id = "contacts", Name = "contacts", Label = "Contacts",
                Fields =
                [
                    new() { Id = "name", Name = "name", Label = "Name", Type = "text", Required = true },
                    new() { Id = "role", Name = "role", Label = "Role", Type = "text" },
                    new() { Id = "company", Name = "company", Label = "Company", Type = "relation", Required = true, RelationTo = "companies" }
                ]
            }
        ]
    };

    [Fact]
    public async Task ScriptCreatesCustomDatabaseRecordsAndLiveMcpEndpointWithPersistentData()
    {
        await using var api = await ApiFixture.StartAsync();
        var workspace = await CreateWorkspace(api.Client);
        var databasePath = $"/api/workspaces/{workspace.Id}/database";
        using var created = await api.Client.PostAsJsonAsync(databasePath, CustomDatabase);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(databasePath, created.Headers.Location!.OriginalString);
        Assert.False((await Read<DatabaseResponse>(created)).Running);
        Assert.Empty(await api.Client.GetFromJsonAsync<DatabaseRecordResponse[]>($"{databasePath}/tables/companies/records") ?? []);

        var company = await CreateRecord(api.Client, $"{databasePath}/tables/companies/records", new { name = "Scripted company" });
        var contact = await CreateRecord(api.Client, $"{databasePath}/tables/contacts/records",
            new { name = "Sam", role = "Founder", company = company.Id });
        var recordPath = $"{databasePath}/tables/contacts/records/{contact.Id}";
        var fetched = await api.Client.GetFromJsonAsync<DatabaseRecordResponse>(recordPath);
        Assert.Equal(company.Id, fetched!.Values["company"].GetString());
        using var updated = await api.Client.PutAsJsonAsync(recordPath, new { values = new { name = "Sam Rivera", company = company.Id } });
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var updatedRecord = await Read<DatabaseRecordResponse>(updated);
        Assert.Equal("Sam Rivera", updatedRecord.Values["name"].GetString());
        Assert.False(updatedRecord.Values.ContainsKey("role"));

        using var started = await api.Client.PostAsync($"{databasePath}/start", null);
        Assert.Equal(HttpStatusCode.OK, started.StatusCode);
        var running = await Read<DatabaseResponse>(started);
        Assert.True(running.Running);
        Assert.NotNull(running.Endpoint);
        using var startedAgain = await api.Client.PostAsync($"{databasePath}/start", null);
        Assert.Equal(running.Endpoint, (await Read<DatabaseResponse>(startedAgain)).Endpoint);
        Assert.True((await api.Client.GetFromJsonAsync<DatabaseResponse>(databasePath))!.Running);

        await using (var client = await McpClient.CreateAsync(new HttpClientTransport(
            new HttpClientTransportOptions { Endpoint = new Uri(running.Endpoint!) })))
        {
            var schema = await client.CallToolAsync("database_schema", new Dictionary<string, object?>());
            Assert.NotEqual(true, schema.IsError);
            Assert.Equal(2, schema.StructuredContent!.Value.GetProperty("data").GetProperty("tables").GetArrayLength());
            var result = await client.CallToolAsync("database_get_record",
                new Dictionary<string, object?> { ["table"] = "contacts", ["id"] = contact.Id });
            Assert.NotEqual(true, result.IsError);
            Assert.Equal("Sam Rivera", result.StructuredContent!.Value.GetProperty("data").GetProperty("values").GetProperty("name").GetString());
        }

        using var stopped = await api.Client.PostAsync($"{databasePath}/stop", null);
        Assert.Equal(HttpStatusCode.OK, stopped.StatusCode);
        Assert.False((await Read<DatabaseResponse>(stopped)).Running);
        using var stoppedAgain = await api.Client.PostAsync($"{databasePath}/stop", null);
        Assert.Equal(HttpStatusCode.OK, stoppedAgain.StatusCode);
        using var restarted = await api.Client.PostAsync($"{databasePath}/start", null);
        var restartedEndpoint = (await Read<DatabaseResponse>(restarted)).Endpoint!;
        await api.CloseAsync();
        using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        await Assert.ThrowsAsync<HttpRequestException>(() => probe.GetAsync(restartedEndpoint));
        using var reopened = new MockariumStore(api.DatabasePath);
        Assert.Equal(2, reopened.GetDatabaseModel(workspace.Id)!.Tables.Count);
        Assert.Equal("Sam Rivera", Assert.Single(reopened.GetDatabaseRecords(workspace.Id, "contacts")).Values["name"].GetString());
    }

    [Fact]
    public async Task ApiValidatesSchemaAndRecordsWithoutPartialConfigurationOrCrossWorkspaceAccess()
    {
        await using var api = await ApiFixture.StartAsync();
        var first = await CreateWorkspace(api.Client);
        var second = await CreateWorkspace(api.Client);
        var path = $"/api/workspaces/{first.Id}/database";
        using var emptyWorkspace = await api.Client.PostAsJsonAsync("/api/workspaces", new { name = " " });
        await AssertProblem(emptyWorkspace, HttpStatusCode.BadRequest);

        foreach (var json in new[]
        {
            """{"tables":[]}""",
            """{"tables":[null]}""",
            """{"tables":[{"id":"bad","name":"bad","label":"Bad","fields":[null]}]}""",
            """{"tables":[{"id":"bad","name":"bad","label":"Bad","fields":[{"id":"bad","name":"id","label":"Bad","type":"text"}]}]}""",
            """{"tables":[{"id":"bad","name":"bad","label":"Bad","fields":[{"id":"bad","name":"link","label":"Bad","type":"relation","relationTo":"missing"}]}]}"""
        })
        {
            using var invalid = await api.Client.PostAsync(path, new StringContent(json, Encoding.UTF8, "application/json"));
            await AssertProblem(invalid, HttpStatusCode.BadRequest);
            using var notCreated = await api.Client.GetAsync(path);
            await AssertProblem(notCreated, HttpStatusCode.NotFound);
        }

        using var database = await api.Client.PostAsJsonAsync(path, CustomDatabase);
        Assert.Equal(HttpStatusCode.Created, database.StatusCode);
        using var duplicate = await api.Client.PostAsJsonAsync(path, CustomDatabase);
        await AssertProblem(duplicate, HttpStatusCode.Conflict);
        var companies = $"{path}/tables/companies/records";
        foreach (var values in new object[] { new { }, new { name = 42 }, new { name = "Valid", unknown = true } })
        {
            using var invalid = await api.Client.PostAsJsonAsync(companies, new { values });
            await AssertProblem(invalid, HttpStatusCode.BadRequest);
        }
        using var nullValues = await api.Client.PostAsJsonAsync(companies, new { values = (object?)null });
        await AssertProblem(nullValues, HttpStatusCode.BadRequest);
        using var malformed = await api.Client.PostAsync(companies, new StringContent("{", Encoding.UTF8, "application/json"));
        await AssertProblem(malformed, HttpStatusCode.BadRequest);
        using var dangling = await api.Client.PostAsJsonAsync($"{path}/tables/contacts/records",
            new { values = new { name = "Sam", company = "missing" } });
        await AssertProblem(dangling, HttpStatusCode.BadRequest);

        var company = await CreateRecord(api.Client, companies, new { name = "Company" });
        var contacts = $"{path}/tables/contacts/records";
        var contact = await CreateRecord(api.Client, contacts, new { name = "Sam", company = company.Id });
        using var referenced = await api.Client.DeleteAsync($"{companies}/{company.Id}");
        await AssertProblem(referenced, HttpStatusCode.Conflict);
        using var removedTable = await api.Client.PutAsJsonAsync($"{path}/model",
            new UpdateDatabaseModelRequest { Tables = [CustomDatabase.Tables![0]] });
        await AssertProblem(removedTable, HttpStatusCode.Conflict);
        Assert.Equal(2, (await api.Client.GetFromJsonAsync<DatabaseModelResponse>($"{path}/model"))!.Tables.Length);

        foreach (var missingPath in new[]
        {
            "/api/workspaces/missing",
            $"/api/workspaces/{second.Id}/database",
            $"{path}/tables/missing/records",
            $"{companies}/missing",
            $"/api/workspaces/{second.Id}/database/tables/companies/records/{company.Id}"
        })
        {
            using var missing = await api.Client.GetAsync(missingPath);
            await AssertProblem(missing, HttpStatusCode.NotFound);
        }
        using var missingUpdate = await api.Client.PutAsJsonAsync($"{companies}/missing", new { values = new { name = "No" } });
        await AssertProblem(missingUpdate, HttpStatusCode.NotFound);
        using var missingDelete = await api.Client.DeleteAsync($"{companies}/missing");
        await AssertProblem(missingDelete, HttpStatusCode.NotFound);
        using var deletedContact = await api.Client.DeleteAsync($"{contacts}/{contact.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deletedContact.StatusCode);
        using var deletedCompany = await api.Client.DeleteAsync($"{companies}/{company.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deletedCompany.StatusCode);
        using var modelUpdate = await api.Client.PutAsJsonAsync($"{path}/model",
            new UpdateDatabaseModelRequest { Tables = [CustomDatabase.Tables![0]] });
        Assert.Equal(HttpStatusCode.OK, modelUpdate.StatusCode);
        Assert.Single((await Read<DatabaseModelResponse>(modelUpdate)).Tables);
    }

    [Fact]
    public async Task StarterDataAndOpenApiAreAvailableButBrowserAndForeignHostsAreRejected()
    {
        await using var api = await ApiFixture.StartAsync();
        var workspace = await CreateWorkspace(api.Client);
        var path = $"/api/workspaces/{workspace.Id}/database";
        using var created = await api.Client.PostAsJsonAsync(path, new { });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(3, (await api.Client.GetFromJsonAsync<DatabaseModelResponse>($"{path}/model"))!.Tables.Length);
        Assert.Equal(2, (await api.Client.GetFromJsonAsync<DatabaseRecordResponse[]>($"{path}/tables/companies/records"))!.Length);
        Assert.Single((await api.Client.GetFromJsonAsync<WorkspaceResponse[]>("/api/workspaces"))!);

        var spec = await api.Client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");
        var operations = spec.GetProperty("paths").EnumerateObject()
            .SelectMany(route => route.Value.EnumerateObject())
            .Where(operation => operation.Value.TryGetProperty("operationId", out _)).ToArray();
        var names = operations.Select(operation => operation.Value.GetProperty("operationId").GetString()).ToArray();
        foreach (var name in new[] { "CreateWorkspace", "CreateStudio", "GetApplicationSettings", "ListExecutions",
            "CreateEmailMessage", "CreateCalendarEvent", "CreateDatabaseRecord", "ResetStudio" })
            Assert.Contains(name, names);
        Assert.All(operations, operation => Assert.True(operation.Value.TryGetProperty("summary", out _)));

        foreach (var (header, value) in new[]
        {
            ("Host", "attacker.example"),
            ("Origin", "https://attacker.example"),
            ("Origin", "http://localhost"),
            ("Sec-Fetch-Site", "cross-site")
        })
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "/api/workspaces");
            request.Headers.Add(header, value);
            using var rejected = await api.Client.SendAsync(request);
            await AssertProblem(rejected, HttpStatusCode.Forbidden);
        }
    }

    [Fact]
    public async Task ApplicationRoutesManageAllStudiosHistoryPreferencesAndWorkspaceLifecycle()
    {
        await using var api = await ApiFixture.StartAsync();
        var workspace = await CreateWorkspace(api.Client);
        var other = await CreateWorkspace(api.Client);
        var path = $"/api/workspaces/{workspace.Id}";
        var renamed = await Put<WorkspaceResponse>(api.Client, path, new { name = "Renamed application" });
        Assert.Equal("Renamed application", renamed.Name);
        using var select = await api.Client.PostAsync($"{path}/select", null);
        Assert.Equal(HttpStatusCode.OK, select.StatusCode);
        var settings = await Put<ApplicationSettingsResponse>(api.Client, "/api/settings",
            new UpdateApplicationSettingsRequest { NightMode = true, ReduceMotion = true });
        Assert.True(settings.NightMode);
        Assert.True(settings.ReduceMotion);
        Assert.Equal(workspace.Id, settings.ActiveWorkspaceId);
        Assert.Equal(settings, await api.Client.GetFromJsonAsync<ApplicationSettingsResponse>("/api/settings"));

        var endpoints = new List<string>();
        foreach (var (type, tool) in new[] { ("email", "list_folders"), ("database", "database_schema"), ("calendar", "calendar_get_context") })
        {
            var studio = await Post<StudioResponse>(api.Client, $"{path}/studios", new { type });
            Assert.Equal(type, studio.Type);
            Assert.False(studio.Running);
            using var duplicate = await api.Client.PostAsJsonAsync($"{path}/studios", new { type });
            await AssertProblem(duplicate, HttpStatusCode.Conflict);
            using var start = await api.Client.PostAsync($"{path}/studios/{type}/start", null);
            Assert.Equal(HttpStatusCode.OK, start.StatusCode);
            studio = await Read<StudioResponse>(start);
            Assert.True(studio.Running);
            endpoints.Add(studio.Endpoint!);
            await using var client = await McpClient.CreateAsync(new HttpClientTransport(
                new HttpClientTransportOptions { Endpoint = new Uri(studio.Endpoint!) }));
            Assert.NotEqual(true, (await client.CallToolAsync(tool, new Dictionary<string, object?>())).IsError);

            using var reset = await api.Client.PostAsync($"{path}/studios/{type}/reset", null);
            Assert.Equal(HttpStatusCode.OK, reset.StatusCode);
            Assert.True((await Read<StudioResponse>(reset)).Running);
            using var stop = await api.Client.PostAsync($"{path}/studios/{type}/stop", null);
            Assert.Equal(HttpStatusCode.OK, stop.StatusCode);
            Assert.False((await Read<StudioResponse>(stop)).Running);
            using var restart = await api.Client.PostAsync($"{path}/studios/{type}/start", null);
            Assert.Equal(HttpStatusCode.OK, restart.StatusCode);
            endpoints.Add((await Read<StudioResponse>(restart)).Endpoint!);
        }
        var studios = await api.Client.GetFromJsonAsync<StudioResponse[]>($"{path}/studios");
        Assert.Equal(3, studios!.Length);
        Assert.All(studios, studio => Assert.True(studio.Running));
        var history = await api.Client.GetFromJsonAsync<ExecutionResponse[]>($"{path}/executions");
        Assert.Equal(3, history!.Length);
        Assert.All(history, entry => Assert.True(entry.Success));
        Assert.Empty((await api.Client.GetFromJsonAsync<ExecutionResponse[]>($"/api/workspaces/{other.Id}/executions"))!);
        Assert.Empty((await api.Client.GetFromJsonAsync<StudioResponse[]>($"/api/workspaces/{other.Id}/studios"))!);
        using var badLimit = await api.Client.GetAsync($"{path}/executions?limit=0");
        await AssertProblem(badLimit, HttpStatusCode.BadRequest);
        using var badType = await api.Client.PostAsJsonAsync($"{path}/studios", new { type = "unknown" });
        await AssertProblem(badType, HttpStatusCode.BadRequest);
        using var missing = await api.Client.PostAsync($"/api/workspaces/{other.Id}/studios/email/start", null);
        await AssertProblem(missing, HttpStatusCode.NotFound);

        await Delete(api.Client, path);
        using var deleted = await api.Client.GetAsync(path);
        await AssertProblem(deleted, HttpStatusCode.NotFound);
        using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        foreach (var endpoint in endpoints)
            await Assert.ThrowsAsync<HttpRequestException>(() => probe.GetAsync(endpoint));
        await api.CloseAsync();
        using var reopened = new MockariumStore(api.DatabasePath);
        Assert.Equal(other.Id, reopened.GetActiveWorkspaceId());
        Assert.True(reopened.GetNightMode());
        Assert.True(reopened.GetReduceMotion());
        Assert.Equal(other.Id, Assert.Single(reopened.ListWorkspaces()).Id);
    }

    [Fact]
    public async Task EmailRoutesSupportScriptedMailboxSetupAndPreserveValidationAndThreading()
    {
        await using var api = await ApiFixture.StartAsync();
        var workspace = await CreateWorkspace(api.Client);
        var other = await CreateWorkspace(api.Client);
        var path = $"/api/workspaces/{workspace.Id}/email";
        await Post<StudioResponse>(api.Client, $"/api/workspaces/{workspace.Id}/studios", new { type = "email" });
        await Post<StudioResponse>(api.Client, $"/api/workspaces/{other.Id}/studios", new { type = "email" });
        var profile = await Put<EmailProfileResponse>(api.Client, $"{path}/profile",
            new SaveEmailProfileRequest { Name = "Scripted owner", Email = "owner@example.test" });
        Assert.Equal(profile, await api.Client.GetFromJsonAsync<EmailProfileResponse>($"{path}/profile"));
        var folder = await Post<EmailFolderResponse>(api.Client, $"{path}/folders", new { name = "Script folder/Inbox %2F" });
        Assert.Contains((await api.Client.GetFromJsonAsync<EmailFolderResponse[]>($"{path}/folders"))!, item => item.Name == folder.Name);
        var contact = await Post<EmailContactResponse>(api.Client, $"{path}/contacts",
            new SaveEmailContactRequest { Name = "Sam", Email = "sam/rest+test@example.test", Company = "Test company" });
        contact = await Put<EmailContactResponse>(api.Client, $"{path}/contacts/by-email?email={Uri.EscapeDataString(contact.Email)}",
            new SaveEmailContactRequest { Name = "Sam Rivera", Email = "sam.rivera@example.test" });
        Assert.Equal(contact.Email, Assert.Single((await api.Client.GetFromJsonAsync<EmailContactResponse[]>($"{path}/contacts?query=rivera"))!).Email);
        using var duplicate = await api.Client.PostAsJsonAsync($"{path}/contacts",
            new SaveEmailContactRequest { Name = "Duplicate", Email = contact.Email });
        await AssertProblem(duplicate, HttpStatusCode.Conflict);

        var request = new SaveEmailMessageRequest
        {
            Folder = folder.Name, FromName = profile.Name, FromEmail = profile.Email, ToEmail = contact.Email,
            Subject = "Scripted message", Body = "Created through REST", SentAt = DateTimeOffset.Parse("2026-11-30T11:00:00+01:00")
        };
        var message = await Post<EmailMessageResponse>(api.Client, $"{path}/messages", request);
        Assert.Equal(request.SentAt.ToUniversalTime(), message.SentAt);
        var reply = await Post<EmailMessageResponse>(api.Client, $"{path}/messages",
            request with { Subject = "Reply", ParentEmailId = message.Id });
        message = await Put<EmailMessageResponse>(api.Client, $"{path}/messages/{message.Id}",
            request with { Subject = "Updated by script", Folder = "Archive" });
        Assert.Equal("Updated by script", message.Subject);
        Assert.Equal(message.Id, Assert.Single((await api.Client.GetFromJsonAsync<EmailMessageResponse[]>($"{path}/messages?folder=Archive&query=Updated"))!).Id);
        using var fullFolder = await api.Client.DeleteAsync($"{path}/folders/by-name?name={Uri.EscapeDataString(folder.Name)}");
        await AssertProblem(fullFolder, HttpStatusCode.Conflict);
        using var standard = await api.Client.DeleteAsync($"{path}/folders/by-name?name=Inbox");
        await AssertProblem(standard, HttpStatusCode.Conflict);
        using var invalid = await api.Client.PostAsJsonAsync($"{path}/messages", request with { FromEmail = "invalid" });
        await AssertProblem(invalid, HttpStatusCode.BadRequest);
        using var dangling = await api.Client.PostAsJsonAsync($"{path}/messages", request with { ParentEmailId = "missing" });
        await AssertProblem(dangling, HttpStatusCode.Conflict);
        using var unknownFolder = await api.Client.PostAsJsonAsync($"{path}/messages", request with { Folder = "missing" });
        await AssertProblem(unknownFolder, HttpStatusCode.Conflict);
        using var isolated = await api.Client.GetAsync($"/api/workspaces/{other.Id}/email/messages/{message.Id}");
        await AssertProblem(isolated, HttpStatusCode.NotFound);
        using var missingUpdate = await api.Client.PutAsJsonAsync($"{path}/messages/missing", request);
        await AssertProblem(missingUpdate, HttpStatusCode.NotFound);
        using var missingContact = await api.Client.DeleteAsync($"{path}/contacts/by-email?email=missing@example.test");
        await AssertProblem(missingContact, HttpStatusCode.NotFound);

        await Delete(api.Client, $"{path}/messages/{message.Id}");
        Assert.Null((await api.Client.GetFromJsonAsync<EmailMessageResponse>($"{path}/messages/{reply.Id}"))!.ParentEmailId);
        await Delete(api.Client, $"{path}/messages/{reply.Id}");
        await Delete(api.Client, $"{path}/folders/by-name?name={Uri.EscapeDataString(folder.Name)}");
        await Delete(api.Client, $"{path}/contacts/by-email?email={Uri.EscapeDataString(contact.Email)}");
        await api.CloseAsync();
        using var reopened = new MockariumStore(api.DatabasePath);
        Assert.Equal("owner@example.test", reopened.GetEmailProfile(workspace.Id).Email);
        Assert.Null(reopened.GetEmail(workspace.Id, message.Id));
    }

    [Fact]
    public async Task CalendarRoutesSupportPeopleEventsClockAndValidatedRelationships()
    {
        await using var api = await ApiFixture.StartAsync();
        var workspace = await CreateWorkspace(api.Client);
        var other = await CreateWorkspace(api.Client);
        var path = $"/api/workspaces/{workspace.Id}/calendar";
        await Post<StudioResponse>(api.Client, $"/api/workspaces/{workspace.Id}/studios", new { type = "calendar" });
        await Post<StudioResponse>(api.Client, $"/api/workspaces/{other.Id}/studios", new { type = "calendar" });
        var owner = new SaveCalendarProfileRequest
        {
            Name = "Owner", Email = "owner@example.test", TimeZone = "Europe/Warsaw",
            WorkStart = "08:00", WorkEnd = "16:00", CurrentTime = DateTimeOffset.Parse("2026-11-30T11:00:00+01:00")
        };
        var profile = await Put<CalendarProfileResponse>(api.Client, $"{path}/profile", owner);
        Assert.Equal(owner.CurrentTime.ToUniversalTime(), profile.CurrentTime);
        Assert.Equal(profile, await api.Client.GetFromJsonAsync<CalendarProfileResponse>($"{path}/profile"));
        var personRequest = new SaveCalendarPersonRequest
        {
            Name = "Sam", Email = "sam@example.test", TimeZone = "Europe/London", WorkStart = "09:00", WorkEnd = "17:00"
        };
        var person = await Post<CalendarPersonResponse>(api.Client, $"{path}/people", personRequest);
        using var duplicate = await api.Client.PostAsJsonAsync($"{path}/people", personRequest);
        await AssertProblem(duplicate, HttpStatusCode.Conflict);
        var eventRequest = new SaveCalendarEventRequest
        {
            Title = "REST meeting", Description = "Created by script", Location = "Simulated room",
            StartAt = DateTimeOffset.Parse("2026-12-01T11:00:00+01:00"), EndAt = DateTimeOffset.Parse("2026-12-01T12:00:00+01:00"),
            OrganizerEmail = person.Email, Attendees = [new() { Email = profile.Email, Response = "accepted" }]
        };
        var item = await Post<CalendarEventResponse>(api.Client, $"{path}/events", eventRequest);
        Assert.Equal(eventRequest.StartAt.ToUniversalTime(), item.StartAt);
        person = await Put<CalendarPersonResponse>(api.Client, $"{path}/people/{person.Id}",
            personRequest with { Email = "renamed@example.test" });
        Assert.Equal(person.Email, (await api.Client.GetFromJsonAsync<CalendarEventResponse>($"{path}/events/{item.Id}"))!.OrganizerEmail);
        await Put<CalendarProfileResponse>(api.Client, $"{path}/profile", owner with { Email = "new.owner@example.test" });
        Assert.Equal("new.owner@example.test",
            Assert.Single((await api.Client.GetFromJsonAsync<CalendarEventResponse>($"{path}/events/{item.Id}"))!.Attendees).Email);
        using var organizes = await api.Client.DeleteAsync($"{path}/people/{person.Id}");
        await AssertProblem(organizes, HttpStatusCode.Conflict);
        var found = await api.Client.GetFromJsonAsync<CalendarEventResponse[]>(
            $"{path}/events?from=2026-12-01T09:00:00Z&to=2026-12-01T12:00:00Z&query=REST&participant={person.Email}");
        Assert.Equal(item.Id, Assert.Single(found!).Id);
        item = await Put<CalendarEventResponse>(api.Client, $"{path}/events/{item.Id}",
            eventRequest with { OrganizerEmail = person.Email, Status = "cancelled", Attendees = [] });
        Assert.Equal("cancelled", item.Status);
        Assert.Empty((await api.Client.GetFromJsonAsync<CalendarEventResponse[]>($"{path}/events?query=REST"))!);
        Assert.Single((await api.Client.GetFromJsonAsync<CalendarEventResponse[]>($"{path}/events?query=REST&includeCancelled=true"))!);
        var state = await api.Client.GetFromJsonAsync<CalendarStateResponse>(path);
        Assert.Contains(state!.People, candidate => candidate.Id == person.Id);
        Assert.Contains(state.Events, candidate => candidate.Id == item.Id);

        foreach (var invalidRequest in new[]
        {
            eventRequest with { EndAt = eventRequest.StartAt },
            eventRequest with { EndAt = eventRequest.StartAt.AddDays(15) },
            eventRequest with { Attendees = [null!] },
            eventRequest with { Attendees = [new() { Email = eventRequest.OrganizerEmail, Response = "accepted" }] }
        })
        {
            using var invalid = await api.Client.PostAsJsonAsync($"{path}/events", invalidRequest);
            await AssertProblem(invalid, HttpStatusCode.BadRequest);
        }
        using var invalidZone = await api.Client.PutAsJsonAsync($"{path}/profile", owner with { TimeZone = "Not/AZone" });
        await AssertProblem(invalidZone, HttpStatusCode.BadRequest);
        using var invalidHours = await api.Client.PostAsJsonAsync($"{path}/people", personRequest with { WorkEnd = "08:00" });
        await AssertProblem(invalidHours, HttpStatusCode.BadRequest);
        using var invalidRange = await api.Client.GetAsync($"{path}/events?from=2026-12-02T00:00:00Z&to=2026-12-01T00:00:00Z");
        await AssertProblem(invalidRange, HttpStatusCode.BadRequest);
        using var isolated = await api.Client.GetAsync($"/api/workspaces/{other.Id}/calendar/events/{item.Id}");
        await AssertProblem(isolated, HttpStatusCode.NotFound);
        using var missing = await api.Client.PutAsJsonAsync($"{path}/people/missing", personRequest);
        await AssertProblem(missing, HttpStatusCode.NotFound);
        await Delete(api.Client, $"{path}/events/{item.Id}");
        await Delete(api.Client, $"{path}/people/{person.Id}");
        await api.CloseAsync();
        using var reopened = new MockariumStore(api.DatabasePath);
        Assert.Equal("Europe/Warsaw", reopened.GetCalendarProfile(workspace.Id).TimeZone);
        Assert.Equal("new.owner@example.test", reopened.GetCalendarProfile(workspace.Id).Email);
    }

    private static async Task<T> Post<T>(HttpClient client, string path, object request)
    {
        using var response = await client.PostAsJsonAsync(path, request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        using var get = await client.GetAsync(response.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        return await Read<T>(response);
    }

    private static async Task<T> Put<T>(HttpClient client, string path, object request)
    {
        using var response = await client.PutAsJsonAsync(path, request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await Read<T>(response);
    }

    private static async Task Delete(HttpClient client, string path)
    {
        using var response = await client.DeleteAsync(path);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsByteArrayAsync());
    }

    private static async Task<WorkspaceResponse> CreateWorkspace(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync("/api/workspaces", new { name = "Scripted test" });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var workspace = await Read<WorkspaceResponse>(response);
        Assert.Equal($"/api/workspaces/{workspace.Id}", response.Headers.Location!.OriginalString);
        using var get = await client.GetAsync(response.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        return workspace;
    }

    private static async Task<DatabaseRecordResponse> CreateRecord(HttpClient client, string path, object values)
    {
        using var response = await client.PostAsJsonAsync(path, new { values });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var record = await Read<DatabaseRecordResponse>(response);
        Assert.Equal($"{path}/{record.Id}", response.Headers.Location!.OriginalString);
        return record;
    }

    private static async Task<T> Read<T>(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<T>() ?? throw new InvalidOperationException("Missing API response.");

    private static async Task AssertProblem(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        var problem = await Read<JsonElement>(response);
        Assert.Equal((int)expected, problem.GetProperty("status").GetInt32());
    }

    private sealed class ApiFixture(WebApplication app, HttpClient client, string databasePath) : IAsyncDisposable
    {
        private bool _closed;
        public HttpClient Client { get; } = client;
        public string DatabasePath { get; } = databasePath;

        public static async Task<ApiFixture> StartAsync()
        {
            var databasePath = Path.Combine(Path.GetTempPath(), $"mockarium-api-test-{Guid.NewGuid():N}.sqlite");
            var app = ApiApplication.Build(["--Port", "0", "--DatabasePath", databasePath, "--Logging:LogLevel:Default", "None"]);
            await app.StartAsync();
            var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
            return new ApiFixture(app, new HttpClient { BaseAddress = new Uri(address) }, databasePath);
        }

        public async Task CloseAsync()
        {
            if (_closed) return;
            await app.StopAsync();
            await app.DisposeAsync();
            _closed = true;
        }

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await CloseAsync();
            File.Delete(DatabasePath);
            File.Delete(DatabasePath + "-wal");
            File.Delete(DatabasePath + "-shm");
        }
    }
}
