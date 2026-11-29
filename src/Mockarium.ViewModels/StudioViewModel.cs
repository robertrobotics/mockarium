using System.Collections.ObjectModel;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Mockarium.Core;
using Mockarium.Core.Mcp;
using Mockarium.Core.Storage;

namespace Mockarium.ViewModels;

public sealed record ToolViewModel(string Name, string Description, string Inputs, string Schema);
public sealed record StarterGuide(string Title, string Contents, string FirstTask, IReadOnlyList<string> Highlights);
public sealed record SetupStepViewModel(int Number, string Title, string Caption, bool IsDone, bool IsCurrent);
public sealed record ClientChoice(ConnectClient Client, bool IsSelected);

public abstract partial class StudioViewModel : ObservableObject
{
    private readonly DesktopViewModel _shell;
    private readonly MockariumStore _store;
    private readonly McpRuntime _runtime;
    private readonly IPlatformServices _platform;
    private string? _workspaceId;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    [NotifyPropertyChangedFor(nameof(ToggleText))]
    private bool isRunning;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasEndpoint))]
    [NotifyPropertyChangedFor(nameof(ConnectionSnippet))]
    private string endpoint = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    private bool isConfigured;

    [ObservableProperty]
    private bool showTools;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowSetup))]
    private bool setupOpen;

    [ObservableProperty]
    private bool agentConnected;

    [ObservableProperty]
    private string lastAgentTool = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ConnectionSnippet))]
    [NotifyPropertyChangedFor(nameof(ClientChoices))]
    private ConnectClient selectedClient = ConnectClient.All[0];

    [ObservableProperty]
    private bool snippetCopied;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(VisibleTools))]
    [NotifyPropertyChangedFor(nameof(NoMatchingTools))]
    private string toolSearch = "";

    protected StudioViewModel(
        DesktopViewModel shell, MockariumStore store, McpRuntime runtime, IPlatformServices platform,
        string type, string title, string description, string symbol)
    {
        _shell = shell;
        _store = store;
        _runtime = runtime;
        _platform = platform;
        Type = type;
        Title = title;
        Description = description;
        Symbol = symbol;
    }

    public string Type { get; }
    public string Title { get; }
    public string Description { get; }
    public string Symbol { get; }
    public abstract StarterGuide Starter { get; }
    public abstract IReadOnlyList<string> SuggestedPrompts { get; }
    public string StatusText => IsRunning ? "Running" : IsConfigured ? "Not running" : "Not set up";
    public string ToggleText => IsRunning ? "Stop server" : "Start server";
    public bool HasEndpoint => !string.IsNullOrEmpty(Endpoint);
    public bool HasWorkspace => _workspaceId is not null;
    public bool ShowSetup => HasWorkspace && SetupOpen;
    public int SetupStep => !IsConfigured ? 0 : AgentConnected ? 3 : IsRunning ? 2 : 1;
    public bool IsStepData => SetupStep == 0;
    public bool IsStepLaunch => SetupStep == 1;
    public bool IsStepConnect => SetupStep == 2;
    public bool IsStepDone => SetupStep == 3;
    public IReadOnlyList<SetupStepViewModel> SetupSteps =>
    [
        new(1, "Starter data", "Fill this studio with realistic samples", SetupStep > 0, SetupStep == 0),
        new(2, "Start the server", "Open a local port for your agent", SetupStep > 1, SetupStep == 1),
        new(3, "Connect your agent", "Paste the settings and watch it call in", SetupStep == 3, SetupStep == 2)
    ];
    public IReadOnlyList<ClientChoice> ClientChoices =>
        ConnectClient.All.Select(client => new ClientChoice(client, client == SelectedClient)).ToArray();
    public string ConnectionSnippet => HasEndpoint ? SelectedClient.Snippet(Type, Endpoint) : "";
    public string AgentStatusText => string.IsNullOrEmpty(LastAgentTool)
        ? "Your agent has connected to this studio before."
        : $"Your agent just called {LastAgentTool}.";
    public ObservableCollection<ToolViewModel> Tools { get; } = [];
    public IReadOnlyList<ToolViewModel> VisibleTools
    {
        get
        {
            var query = ToolSearch.Trim();
            return query.Length == 0 ? Tools : Tools.Where(tool =>
                tool.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                tool.Description.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                tool.Inputs.Contains(query, StringComparison.OrdinalIgnoreCase)).ToArray();
        }
    }
    public bool NoMatchingTools => VisibleTools.Count == 0;
    protected string WorkspaceId => _workspaceId ?? throw new InvalidOperationException("Choose a workspace first.");
    protected MockariumStore Store => _store;
    protected DesktopViewModel Shell => _shell;
    protected IPlatformServices Platform => _platform;

    internal void LoadWorkspace(string? workspaceId)
    {
        _workspaceId = workspaceId;
        OnPropertyChanged(nameof(HasWorkspace));
        OnPropertyChanged(nameof(ShowSetup));
        ShowTools = false;
        ToolSearch = "";
        LastAgentTool = "";
        RefreshServer();
        SetupOpen = !AgentConnected;
        LoadData();
    }

    partial void OnIsRunningChanged(bool value) => NotifySetupChanged();
    partial void OnIsConfiguredChanged(bool value) => NotifySetupChanged();
    partial void OnAgentConnectedChanged(bool value) => NotifySetupChanged();
    partial void OnLastAgentToolChanged(string value) => OnPropertyChanged(nameof(AgentStatusText));

    private void NotifySetupChanged()
    {
        OnPropertyChanged(nameof(SetupStep));
        OnPropertyChanged(nameof(SetupSteps));
        OnPropertyChanged(nameof(IsStepData));
        OnPropertyChanged(nameof(IsStepLaunch));
        OnPropertyChanged(nameof(IsStepConnect));
        OnPropertyChanged(nameof(IsStepDone));
    }

    internal void NoteAgentCall(ExecutionEvent entry)
    {
        if (!string.Equals(entry.ServerName, Type, StringComparison.OrdinalIgnoreCase)) return;
        LastAgentTool = entry.ToolName;
        AgentConnected = true;
    }

    protected abstract void LoadData();
    protected abstract void ResetData();
    protected virtual void BeforeToggleServer() { }
    internal virtual bool HasUnsavedChanges => false;
    internal virtual void OnAgentExecution(ExecutionEvent entry) { }

    protected async Task RefreshDataAsync() => await _shell.RunAsync(async () =>
    {
        if (HasUnsavedChanges && !await _platform.ConfirmAsync("Discard unsaved changes",
            $"Reload {Title} and discard its unsaved changes?"))
            return;
        LoadData();
    });

    protected Task<bool> ConfirmDiscardAsync(bool hasChanges, string description) =>
        !hasChanges ? Task.FromResult(true) : _platform.ConfirmAsync(
            "Discard unsaved changes", $"Discard the unsaved {description}?");

    protected void RefreshServer()
    {
        var server = _workspaceId is null ? null : _store.ListServers(_workspaceId).FirstOrDefault(candidate => candidate.Type == Type);
        var current = server is null ? null : _runtime.GetServer(server.WorkspaceId, server.Id);
        IsConfigured = current is not null;
        IsRunning = current?.Running ?? false;
        Endpoint = current?.Endpoint ?? "";
        AgentConnected = server is not null && _workspaceId is not null &&
            _store.HasExecutionEvent(_workspaceId, server.Name);
        Tools.Clear();
        if (current is not null)
            foreach (var tool in _runtime.GetTools(current.WorkspaceId, current.Id))
            {
                var inputs = tool.InputSchema.TryGetProperty("properties", out var properties)
                    ? string.Join(", ", properties.EnumerateObject().Select(field => field.Name)) : "";
                Tools.Add(new ToolViewModel(tool.Name, tool.Description ?? "", inputs,
                    JsonSerializer.Serialize(tool.InputSchema, MockariumJson.IndentedOptions)));
            }
        OnPropertyChanged(nameof(VisibleTools));
        OnPropertyChanged(nameof(NoMatchingTools));
    }

    [RelayCommand]
    private void Open() => _shell.OpenStudio(Type);

    [RelayCommand]
    private void CreateStarter() => _shell.Run(() =>
    {
        if (_store.ListServers(WorkspaceId).Any(server => server.Type == Type))
            throw new InvalidOperationException($"This workspace already has a {Title}.");
        _store.AddServer(WorkspaceId, Type);
        RefreshServer();
        LoadData();
        _shell.Notice = $"{Title} starter data is ready.";
    });

    [RelayCommand]
    private async Task ToggleServerAsync() => await _shell.RunAsync(async () =>
    {
        BeforeToggleServer();
        var server = EnsureServer();
        if (_runtime.GetServer(WorkspaceId, server.Id)?.Running == true)
            await _runtime.StopAsync(WorkspaceId, server.Id);
        else
            await _runtime.StartAsync(WorkspaceId, server.Id);
        RefreshServer();
        _shell.Notice = $"{Title} server {(IsRunning ? "started" : "stopped")}.";
    });

    internal async Task StartIfStoppedAsync()
    {
        BeforeToggleServer();
        var server = EnsureServer();
        if (_runtime.GetServer(WorkspaceId, server.Id)?.Running != true)
            await _runtime.StartAsync(WorkspaceId, server.Id);
        RefreshServer();
    }

    internal async Task StopIfRunningAsync()
    {
        if (!IsRunning) return;
        var server = _store.ListServers(WorkspaceId).First(candidate => candidate.Type == Type);
        await _runtime.StopAsync(WorkspaceId, server.Id);
        RefreshServer();
    }

    private MockServer EnsureServer()
    {
        var server = _store.ListServers(WorkspaceId).FirstOrDefault(candidate => candidate.Type == Type);
        if (server is not null) return server;
        server = _store.AddServer(WorkspaceId, Type);
        RefreshServer();
        LoadData();
        return server;
    }

    [RelayCommand]
    private async Task RestoreAsync()
    {
        if (!HasWorkspace || !IsConfigured)
        {
            _shell.Error = "Create the starter data first.";
            return;
        }
        if (!await _platform.ConfirmAsync("Restore starter data",
            $"Replace the {Title} data with its starter fixtures? Saved execution history will be kept."))
            return;
        _shell.Run(() =>
        {
            ResetData();
            LoadData();
            _shell.Notice = $"{Title} starter data restored.";
        });
    }

    [RelayCommand]
    private void ToggleTools() => ShowTools = !ShowTools;

    [RelayCommand]
    private async Task CopyEndpointAsync() => await _shell.RunAsync(async () =>
    {
        if (!HasEndpoint) throw new InvalidOperationException("Start the server before copying its endpoint.");
        await _platform.CopyTextAsync(Endpoint);
        _shell.Notice = "Endpoint copied.";
    });

    [RelayCommand]
    private async Task CopyConfigurationAsync() => await _shell.RunAsync(async () =>
    {
        if (!HasEndpoint) throw new InvalidOperationException("Start the server before copying its configuration.");
        await _platform.CopyTextAsync(ConnectionSnippet);
        _shell.Notice = $"{SelectedClient.Name} configuration copied.";
        FlashCopied();
    });

    [RelayCommand]
    private void SelectClient(ConnectClient? client)
    {
        if (client is not null) SelectedClient = client;
    }

    [RelayCommand]
    private void CloseSetup() => SetupOpen = false;

    [RelayCommand]
    private void OpenSetup() => SetupOpen = true;

    [RelayCommand]
    private async Task CopyPromptAsync(string? prompt) => await _shell.RunAsync(async () =>
    {
        if (string.IsNullOrWhiteSpace(prompt)) return;
        await _platform.CopyTextAsync(prompt);
        _shell.Notice = "Prompt copied. Paste it into your agent.";
    });

    private void FlashCopied()
    {
        SnippetCopied = true;
        _ = ResetCopiedAsync();
    }

    private async Task ResetCopiedAsync()
    {
        await Task.Delay(1800);
        _platform.Post(() => SnippetCopied = false);
    }

    [RelayCommand]
    private async Task CopyToolSchemaAsync(ToolViewModel? tool) => await _shell.RunAsync(async () =>
    {
        if (tool is null) throw new InvalidOperationException("Choose a tool first.");
        await _platform.CopyTextAsync(tool.Schema);
        _shell.Notice = $"Schema for {tool.Name} copied.";
    });
}
