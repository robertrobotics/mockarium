using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Mockarium.Core;

namespace Mockarium.ViewModels;

public sealed record ActivityItem(string Tool, string Server, string Duration, string When, bool Success);

public sealed partial class OverviewViewModel : ObservableObject
{
    private const int RecentLimit = 6;

    public DesktopViewModel Shell { get; }
    public IReadOnlyList<StudioViewModel> Studios { get; }
    public int RunningCount => Studios.Count(studio => studio.IsRunning);
    public int StudioCount => Studios.Count;
    public double GaugeValue => Studios.Count == 0 ? 0 : (double)RunningCount / Studios.Count;
    public bool AllRunning => RunningCount == Studios.Count;
    public bool AnyRunning => RunningCount > 0;
    public string Headline => RunningCount switch
    {
        0 => "Everything is quiet",
        _ when AllRunning => "All studios online",
        _ => $"{RunningCount} of {Studios.Count} studios online"
    };
    public string HeadlineHint => RunningCount switch
    {
        0 => "Launch the studios to give your agent a mailbox, a database and a calendar.",
        _ when AllRunning => "Your agent can use every studio. Watch its calls in Live Inspector.",
        _ => "Launch the rest, or open a studio for its connection settings."
    };
    public IReadOnlyList<ActivityItem> RecentCalls { get; private set; } = [];
    public bool HasRecentCalls => RecentCalls.Count > 0;

    public OverviewViewModel(DesktopViewModel shell, IReadOnlyList<StudioViewModel> studios)
    {
        Shell = shell;
        Studios = studios;
        foreach (var studio in Studios)
            studio.PropertyChanged += (_, change) =>
            {
                if (change.PropertyName == nameof(StudioViewModel.IsRunning)) NotifyRunningChanged();
            };
        shell.Inspector.Changed += (_, _) => RefreshRecent();
    }

    private void NotifyRunningChanged()
    {
        OnPropertyChanged(nameof(RunningCount));
        OnPropertyChanged(nameof(GaugeValue));
        OnPropertyChanged(nameof(AllRunning));
        OnPropertyChanged(nameof(AnyRunning));
        OnPropertyChanged(nameof(Headline));
        OnPropertyChanged(nameof(HeadlineHint));
    }

    private void RefreshRecent()
    {
        RecentCalls = Shell.Inspector.Recent(RecentLimit).Select(entry => new ActivityItem(
            entry.ToolName, entry.ServerName, $"{entry.DurationMs} ms",
            DateTimeOffset.TryParse(entry.CreatedAt, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var at)
                ? at.ToLocalTime().ToString("HH:mm:ss", CultureInfo.CurrentCulture) : "",
            entry.Success)).ToArray();
        OnPropertyChanged(nameof(RecentCalls));
        OnPropertyChanged(nameof(HasRecentCalls));
    }

    [RelayCommand]
    private async Task LaunchAllAsync() => await Shell.RunAsync(async () =>
    {
        if (!Shell.HasWorkspace) throw new InvalidOperationException("Create a workspace first.");
        foreach (var studio in Studios) await studio.StartIfStoppedAsync();
        Shell.Notice = "All studios are online.";
    });

    [RelayCommand]
    private async Task StopAllAsync() => await Shell.RunAsync(async () =>
    {
        foreach (var studio in Studios) await studio.StopIfRunningAsync();
        Shell.Notice = "All studios stopped.";
    });
}
