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
