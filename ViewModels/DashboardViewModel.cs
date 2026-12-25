using DemoMVC.Models;

namespace DemoMVC.ViewModels;

public class DashboardViewModel
{
    public int StudentCount { get; init; }
    public int ExamCount { get; init; }
    public int AttemptCount { get; init; }
    public int PassedCount { get; init; }
    public int FailedCount { get; init; }
    public double PassRate => PassedCount + FailedCount == 0
        ? 0
        : PassedCount * 100d / (PassedCount + FailedCount);
    public IReadOnlyList<MonthlyAttemptStat> MonthlyStats { get; init; } = [];
    public IReadOnlyList<Exam> UpcomingExams { get; init; } = [];
    public IReadOnlyList<ActivityLog> RecentActivities { get; init; } = [];
}

public class MonthlyAttemptStat
{
    public string Label { get; init; } = string.Empty;
    public int AttemptCount { get; init; }
    public int PassedCount { get; init; }
    public int FailedCount { get; init; }
}
