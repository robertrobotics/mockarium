# Mockarium

**Build the world. Test the agent.**

Mockarium is a local-first desktop application for testing AI agents against simulated MCP services. It provides realistic Email, Database, and Calendar workspaces and shows the real tool calls agents make; it is not an AI agent builder.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/media/overview-night.png">
  <img src="docs/media/overview.png" alt="Mockarium aurora workbench with the workspace switcher, live server gauge, studio cards and the day and night switch.">
</picture>

<sub>Previews show the Avalonia client; the Windows client shares its palette and setup flow.</sub>

## Desktop applications

The application targets **.NET 11 only**:

- **Windows:** native WPF client.
- **macOS and Linux:** Avalonia client.

Both clients use the same MVVM layer, domain services, SQLite store, and MCP runtime. MCP listeners bind to loopback; the simulated services do not connect to real email, calendars, or databases.

## Run from source

Install the .NET 11 SDK. In VS Code, open the repository **folder** and install
Microsoft's **C# Dev Kit** extension. In **Run and Debug**, choose **Mockarium
(macOS / Linux)** or **Mockarium (Windows)**, then press **F5**. The
[launch profiles](.vscode/launch.json) build and start the selected client
directly without requiring a startup-project selection.

Alternatively, open [Mockarium.slnx](Mockarium.slnx) in your IDE or use the
terminal commands below.

On macOS and Linux, run the Avalonia client:

```sh
dotnet run --project src/Mockarium.Desktop
```

On Windows, run the WPF client:

```powershell
dotnet run --project src/Mockarium.Wpf
```

## First workspace

Enter a name on the overview and press **Enter** to create your workspace.
[Preview the first run](docs/media/first-run.png).

Every studio opens with a four-step **setup journey** that always shows what to
do next:

1. **Starter data** – create sample content you can edit offline. (Starting a
   server from its overview card creates it for you.)
2. **Start server** – one click starts the loopback MCP endpoint.
3. **Connect agent** – pick your client (VS Code, Cursor, Claude Code or any
   Streamable HTTP client), copy the ready-made configuration or endpoint, and try one
   of the suggested prompts. The guide listens for the first call.
   [Preview the connect step](docs/media/email-connect.png).
4. **Done** – the tool the agent just called is shown, with a shortcut to the
   Live Inspector. [Preview the finished journey](docs/media/email-done-night.png).

The journey can be dismissed and reopened with **Setup guide** in the studio
header; **Connection and tools** keeps the searchable tool catalog with
copyable JSON schemas.
Nothing connects to a real service. The overview shows a gauge of running
servers, **Launch all** and **Stop all** actions, recent agent calls and short
tips. [Preview the Live Inspector](docs/media/inspector.png).

Click the workspace name in the sidebar and type to find another workspace.
Choose a result to switch, or press **Esc** to return. **Manage** contains the
create, rename and delete actions. Switching asks before discarding a draft.
[Preview the workspace picker](docs/media/workspace-picker.png).

Toggle **Night mode** in the top bar at any time. The choice is saved
on this device across workspaces and restarts. Switching does not interrupt
a running server or discard an editor draft. **Reduce motion** is a separate
preference in the sidebar; the WPF client also honors the Windows animation
setting. [Preview day mode](docs/media/overview.png) ·
[Preview night mode](docs/media/overview-night.png).

## Release builds

The GitHub release workflow is configured to create self-contained application
archives for Windows x64 (WPF), macOS arm64 and x64 (Avalonia), and Linux x64
and arm64 (Avalonia). These archives include the .NET runtime; they are not
installers. The macOS archives contain a `Mockarium.app` bundle with an icon.
The workflow has not yet been validated through an actual release. macOS
bundles are not signed or notarized for distribution, so Gatekeeper may block
launch. Native installers and release validation on each operating system
remain future work.

Run tests and build both clients:

```sh
dotnet build -c Release
dotnet test -c Release --no-build
```

## Studios

### Email Studio

Browse a folder and search its messages beside the composer. Open **Sender
and delivery details** for timestamps and reply threading. Simulated send,
reply, and draft tools never contact a real email provider.
[Preview the mailbox](docs/media/email.png).

### Database Studio

Choose a table, then select a row to edit its fields. Use **Model designer**
for changes to the schema. The MCP tools expose validated
record operations, not raw SQL. Save model changes before starting or stopping
the database server. [Preview the record editor](docs/media/database-night.png).

### Calendar Studio

Plan a week with draggable events, people in different time zones, working
hours, invitations, and a simulated clock. Use **Agenda** to set precise times
without dragging. No real invitations are sent. [Preview the week planner](docs/media/calendar-planner.png) ·
[night mode](docs/media/calendar-planner-night.png).

## Scripted application setup (REST API)

The REST API manages workspaces and all three studios: **Email, Database and
Calendar**. It also exposes application preferences, captured agent executions,
and studio MCP lifecycle and starter-data resets. The **Overview** shows startup
instructions under **REST API available - automate Mockarium**, even before a
workspace exists.

Run the separate headless API from the source repository root:

```sh
dotnet run --project src/Mockarium.Api -- --Port 5150
```

It binds only to `127.0.0.1`. It uses the same persisted SQLite database as the
desktop clients by default. Close the desktop app before scripted setup to avoid
stale editor drafts or independent MCP listeners. To use an isolated store, add
`--DatabasePath /absolute/path/to/test.sqlite`. API and MCP listeners stop when
the API process exits; data survives restarts.

Create a workspace and configure all studios using `curl` and `jq`:

```sh
api=http://127.0.0.1:5150/api
workspace=$(curl --fail-with-body -sS "$api/workspaces" \
  -H 'Content-Type: application/json' -d '{"name":"Scripted project"}' | jq -er .id)
for type in email database calendar; do
  curl --fail-with-body -sS "$api/workspaces/$workspace/studios" \
    -H 'Content-Type: application/json' -d "{\"type\":\"$type\"}"
  curl --fail-with-body -sS -X POST "$api/workspaces/$workspace/studios/$type/start"
done
```

Each studio is created with starter data. Connect agents to the `endpoint`
returned by its start request. Start/stop requests are idempotent and report only
listeners owned by this API process.

To create a **custom empty database** instead of database starter data, use a
workspace without a configured database and supply its model:

```sh
workspace=$(curl --fail-with-body -sS "$api/workspaces" \
  -H 'Content-Type: application/json' -d '{"name":"Custom database"}' | jq -er .id)
db="$api/workspaces/$workspace/database"

curl --fail-with-body -sS "$db" -H 'Content-Type: application/json' -d '{
  "tables":[{
    "id":"companies","name":"companies","label":"Companies",
    "fields":[{"id":"company_name","name":"name","label":"Name","type":"text","required":true}]
  }]
}'
curl --fail-with-body -sS "$db/tables/companies/records" \
  -H 'Content-Type: application/json' -d '{"values":{"name":"Northstar Labs"}}'
curl --fail-with-body -sS -X POST "$db/start"
```

Omit `tables` (send `{}`) when creating a database to get starter data instead.
Each workspace supports one studio of each type; create more workspaces for
additional simulated services.

Available routes:

| Method | Route (relative to `/api`) | Purpose |
| --- | --- | --- |
| GET / POST | `/workspaces` | List / create workspaces |
| GET / PUT / DELETE | `/workspaces/{workspaceId}` | Read / rename / delete workspace |
| POST | `/workspaces/{workspaceId}/select` | Set workspace for next desktop launch |
| GET / PUT | `/settings` | Read / replace appearance and motion preferences |
| GET | `/workspaces/{workspaceId}/executions` | Read agent call history (`limit`: 1–1000) |
| GET / POST | `/workspaces/{workspaceId}/studios` | List / create studios with starter data |
| GET | `/workspaces/{workspaceId}/studios/{type}` | Studio configuration and listener status |
| POST | `/workspaces/{workspaceId}/studios/{type}/start` | Start MCP listener |
| POST | `/workspaces/{workspaceId}/studios/{type}/stop` | Stop MCP listener |
| POST | `/workspaces/{workspaceId}/studios/{type}/reset` | Replace studio data with starter fixtures |
| GET / PUT | `/workspaces/{workspaceId}/email/profile` | Read / replace mailbox owner |
| GET / POST | `/workspaces/{workspaceId}/email/folders` | List / create mailbox folders |
| GET / DELETE | `/workspaces/{workspaceId}/email/folders/by-name?name={name}` | Read / delete empty custom folder |
| GET / POST | `/workspaces/{workspaceId}/email/contacts` | Search / create contacts |
| GET / PUT / DELETE | `/workspaces/{workspaceId}/email/contacts/by-email?email={email}` | Read / replace / delete contact |
| GET / POST | `/workspaces/{workspaceId}/email/messages` | Search / create simulated messages |
| GET / PUT / DELETE | `/workspaces/{workspaceId}/email/messages/{id}` | Read / replace / delete message |
| GET | `/workspaces/{workspaceId}/calendar` | Read complete calendar |
| GET / PUT | `/workspaces/{workspaceId}/calendar/profile` | Read / replace owner, working hours and clock |
| GET / POST | `/workspaces/{workspaceId}/calendar/people` | List / create participants |
| GET / PUT / DELETE | `/workspaces/{workspaceId}/calendar/people/{id}` | Read / replace / delete participant |
| GET / POST | `/workspaces/{workspaceId}/calendar/events` | Search / create events |
| GET / PUT / DELETE | `/workspaces/{workspaceId}/calendar/events/{id}` | Read / replace / delete event |
| GET / POST | `/workspaces/{workspaceId}/database` | Status / create database |
| GET / PUT | `/workspaces/{workspaceId}/database/model` | Read / replace schema |
| GET / POST | `/workspaces/{workspaceId}/database/tables/{table}/records` | List / create records |
| GET / PUT / DELETE | `/workspaces/{workspaceId}/database/tables/{table}/records/{id}` | Read / replace / delete record |
| POST | `/workspaces/{workspaceId}/database/start` | Database-only alias for start |
| POST | `/workspaces/{workspaceId}/database/stop` | Database-only alias for stop |

`type` is `email`, `database` or `calendar`. Studio resets are destructive and
preserve only execution history. Workspace deletion stops this process's
listeners and deletes all workspace data, including history. Creating or
selecting a workspace changes the workspace opened on the next desktop launch.

Email searches accept `query`, `folder` and `limit` (1–100). Contact searches
accept `query`. Folder names and contact email addresses are query parameters
so names containing `/` remain usable; URL-encode these values.
Calendar event searches accept `from`, `to`, `query`,
`participant` and `includeCancelled` (false by default). Date/time values use
ISO 8601 offsets and are stored in UTC; working hours use `HH:mm`, and time zones
use IANA names such as `Europe/Warsaw`. Calendar email changes update event
participants, and participants organizing events cannot be deleted until those
events are reassigned or removed. Email messages and calendar events are
simulated; no email or invitations are sent.

Record POST/PUT bodies are `{"values":{...}}`; PUT replaces all values.
IDs are generated on creation. Create relation targets first and use their
returned IDs as relation values. Supported field types are `text`, `email`,
`number`, `boolean`, `date`, and `relation` (with `relationTo` set to a table
name). Existing limits apply: 12 tables, 20 fields per table, 500 records per
table. Schema updates preserve records and reject incompatible changes; deleting
a referenced record returns a conflict rather than breaking relationships.

Creates return **201** with a `Location` header, deletes **204**, invalid input
**400**, missing resources **404**, and conflicting operations **409**. Errors
use Problem Details JSON. This local scripting API has no remote authentication
or browser/CORS access; requests with an `Origin` header are rejected. Do not
expose it through a network proxy.

The OpenAPI specification is at `http://127.0.0.1:5150/openapi/v1.json`.
Requests for every endpoint are included in
[Application.http](src/Mockarium.Api/Application.http),
[Email.http](src/Mockarium.Api/Email.http),
[Calendar.http](src/Mockarium.Api/Calendar.http), and
[Mockarium.Api.http](src/Mockarium.Api/Mockarium.Api.http) (Database).

## Data and migration

The .NET application stores its SQLite database under
`Environment.SpecialFolder.ApplicationData/mockarium/mockarium.sqlite`. If only
an existing database in the alternate `Mockarium` directory is found, the app
reuses it. If both directories contain different databases on a case-sensitive
filesystem, startup stops rather than silently selecting one: back up both and
move the unwanted database elsewhere before restarting. Close all Mockarium
instances before backing up or moving the database, and include any associated
`-wal` and `-shm` files. A compatibility test opens a database generated by the
Electron store and verifies data from all three studios and execution history.
Exact packaged Electron user-data paths have not yet been verified on every OS,
so back up an existing database before the first .NET launch.

## Repository layout

The desktop clients and shared libraries are in [src](src); the integration
and headless UI tests are in [tests](tests). The solution builds and runs
without a JavaScript toolchain.

See [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md),
[docs/PRODUCT.md](docs/PRODUCT.md), and [docs/ROADMAP.md](docs/ROADMAP.md).
Contributor instructions are in [CONTRIBUTING.md](CONTRIBUTING.md).
