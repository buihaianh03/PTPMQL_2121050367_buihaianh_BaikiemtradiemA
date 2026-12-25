using DemoMVC.Data;
using DemoMVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace DemoMVC.Controllers;

public class HomeController(ApplicationDbContext db) : Controller
{
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Index()
    {
        var now = DateTime.Now;
        var monthStart = new DateTime(now.Year, now.Month, 1).AddMonths(-5);
        var monthly = await db.ExamResults
            .Where(result => result.RecordedAt >= monthStart)
            .GroupBy(result => new { result.RecordedAt.Year, result.RecordedAt.Month })
            .Select(group => new
            {
                group.Key.Year,
                group.Key.Month,
                Attempts = group.Count(),
                Passed = group.Count(result => result.Score >= result.Registration.Exam.PassingScore)
            })
            .ToListAsync();

        var monthlyStats = Enumerable.Range(0, 6)
            .Select(offset => monthStart.AddMonths(offset))
            .Select(month =>
            {
                var data = monthly.FirstOrDefault(item =>
                    item.Year == month.Year && item.Month == month.Month);
                var passed = data?.Passed ?? 0;
                var attempts = data?.Attempts ?? 0;
                return new MonthlyAttemptStat
                {
                    Label = month.ToString("MMM", CultureInfo.GetCultureInfo("vi-VN")),
                    AttemptCount = attempts,
                    PassedCount = passed,
                    FailedCount = attempts - passed
                };
            })
            .ToList();

        var model = new DashboardViewModel
        {
            StudentCount = await db.Students.CountAsync(),
            ExamCount = await db.Exams.CountAsync(),
            AttemptCount = await db.ExamResults.CountAsync(),
            PassedCount = await db.ExamResults.CountAsync(result =>
                result.Score >= result.Registration.Exam.PassingScore),
            FailedCount = await db.ExamResults.CountAsync(result =>
                result.Score < result.Registration.Exam.PassingScore),
            MonthlyStats = monthlyStats,
            UpcomingExams = await db.Exams
                .Where(exam => exam.StartsAt >= now)
                .OrderBy(exam => exam.StartsAt)
                .Take(5)
                .ToListAsync(),
            RecentActivities = await db.ActivityLogs
                .OrderByDescending(activity => activity.CreatedAt)
                .Take(8)
                .ToListAsync()
        };

        return View(model);
    }

    [AllowAnonymous]
    public IActionResult Privacy() => View();

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View();
}
