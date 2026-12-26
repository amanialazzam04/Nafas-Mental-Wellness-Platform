namespace Nafas.Models;

public sealed class SharedWellnessViewModel
{
    public IReadOnlyList<SharedWellnessConnectionOption> Connections { get; init; } = [];
    public int? SelectedConnectionId { get; init; }
    public SharedWellnessSummary? Summary { get; init; }
}

public sealed class SharedWellnessConnectionOption
{
    public int ConnectionId { get; init; }
    public string PersonalDisplayName { get; init; } = string.Empty;
}

public sealed class SharedWellnessSummary
{
    public int ConnectionId { get; init; }
    public string PersonalDisplayName { get; init; } = string.Empty;
    public SharedWellnessCategorySummary Mood { get; init; } = new();
    public SharedWellnessCategorySummary Activity { get; init; } = new();
}

public sealed class SharedWellnessCategorySummary
{
    public string Status { get; init; } = string.Empty;
    public int TotalCount { get; init; }
    public int CompletedCount { get; init; }
    public decimal CompletionPercent { get; init; }
    public IReadOnlyList<SharedMoodCount> MoodCounts { get; init; } = [];
    public bool HasData => TotalCount > 0;
}

public sealed class SharedMoodCount
{
    public string MoodValue { get; init; } = string.Empty;
    public int Count { get; init; }
}
