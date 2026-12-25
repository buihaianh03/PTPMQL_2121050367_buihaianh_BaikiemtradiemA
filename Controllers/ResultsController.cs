using DemoMVC.Data;
using DemoMVC.Models;
using DemoMVC.Services;
using DemoMVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Data.Sqlite;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DemoMVC.Controllers;

[Authorize(Roles = "Administrator")]
public class ResultsController(
    ApplicationDbContext db,
    ActivityLogService activityLog) : Controller
{
    private const int PageSize = 10;

    public async Task<IActionResult> Index(
        string? q,
        int? examId,
        string? faculty,
        string? className,
        string? status,
        int page = 1)
    {
        IQueryable<ExamResult> query = db.ExamResults.AsNoTracking()
            .Include(result => result.Registration)
                .ThenInclude(registration => registration.Student)
            .Include(result => result.Registration)
                .ThenInclude(registration => registration.Exam);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var search = q.Trim().ToLower();
            query = query.Where(result =>
                result.Registration.Student.StudentCode.ToLower().Contains(search) ||
                result.Registration.Student.FullName.ToLower().Contains(search) ||
                result.Registration.Exam.Name.ToLower().Contains(search));
        }
        if (examId.HasValue)
        {
            query = query.Where(result => result.Registration.ExamId == examId.Value);
        }
        if (!string.IsNullOrWhiteSpace(faculty))
        {
            query = query.Where(result => result.Registration.Student.Faculty == faculty);
        }
        if (!string.IsNullOrWhiteSpace(className))
        {
            query = query.Where(result => result.Registration.Student.ClassName == className);
        }
        query = status switch
        {
            "passed" => query.Where(result =>
                result.Score >= result.Registration.Exam.PassingScore),
            "failed" => query.Where(result =>
                result.Score < result.Registration.Exam.PassingScore),
            _ => query
        };

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);
        var model = new PagedResult<ExamResult>
        {
            Items = await query.OrderByDescending(result => result.RecordedAt)
                .ThenBy(result => result.Registration.Student.StudentCode)
                .Skip((page - 1) * PageSize).Take(PageSize).ToListAsync(),
            Page = page,
            PageSize = PageSize,
            TotalItems = total
        };

        ViewBag.Query = q;
        ViewBag.ExamId = examId;
        ViewBag.Faculty = faculty;
        ViewBag.ClassName = className;
        ViewBag.Status = status;
        ViewBag.Pagination = new PaginationViewModel
        {
            Page = model.Page,
            TotalPages = model.TotalPages,
            RouteValues = new Dictionary<string, string?>
            {
                ["q"] = q,
                ["examId"] = examId?.ToString(),
                ["faculty"] = faculty,
                ["className"] = className,
                ["status"] = status
            }
        };
        ViewBag.Exams = await db.Exams.AsNoTracking()
            .OrderByDescending(exam => exam.StartsAt)
            .Select(exam => new { exam.Id, exam.Name, exam.ExamCode })
            .ToListAsync();
        ViewBag.Faculties = await db.Students.AsNoTracking()
            .Select(student => student.Faculty).Distinct().OrderBy(value => value).ToListAsync();
        ViewBag.Classes = await db.Students.AsNoTracking()
            .Select(student => student.ClassName).Distinct().OrderBy(value => value).ToListAsync();
        return View(model);
    }

    public async Task<IActionResult> Create(int registrationId)
    {
        var registration = await LoadRegistrationAsync(registrationId);
        if (registration is null)
        {
            return NotFound();
        }

        var latestAttempt = await db.ExamResults
            .Where(result => result.ExamRegistrationId == registrationId)
            .Select(result => (int?)result.AttemptNumber)
            .MaxAsync() ?? 0;
        return View(BuildForm(registration, latestAttempt + 1));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ExamResultFormViewModel model)
    {
        var registration = await LoadRegistrationAsync(model.RegistrationId);
        if (registration is null)
        {
            return NotFound();
        }
        if (model.Score > registration.Exam.MaximumScore)
        {
            ModelState.AddModelError(nameof(model.Score),
                $"Điểm không được vượt thang điểm {registration.Exam.MaximumScore:0.##}.");
        }
        if (!ModelState.IsValid)
        {
            return View(BuildForm(
                registration,
                await NextAttemptAsync(model.RegistrationId),
                submitted: model));
        }

        var attemptNumber = await NextAttemptAsync(model.RegistrationId);
        var result = new ExamResult
        {
            ExamRegistrationId = registration.Id,
            AttemptNumber = attemptNumber,
            Score = model.Score,
            Note = string.IsNullOrWhiteSpace(model.Note) ? null : model.Note.Trim()
        };
        db.ExamResults.Add(result);
        activityLog.Add(
            "Nhập kết quả thi",
            $"{registration.Student.StudentCode} / {registration.Exam.ExamCode} / lần {attemptNumber}");
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is SqliteException
            {
                SqliteErrorCode: 19,
                SqliteExtendedErrorCode: 1555 or 2067
            })
        {
            ModelState.AddModelError(string.Empty, "Kết quả vừa được cập nhật bởi thao tác khác. Hãy tải lại và thử lại.");
            return View(BuildForm(
                registration,
                await NextAttemptAsync(model.RegistrationId),
                submitted: model));
        }

        TempData["Success"] = "Đã lưu kết quả thi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var result = await db.ExamResults.AsNoTracking()
            .Include(item => item.Registration).ThenInclude(registration => registration.Student)
            .Include(item => item.Registration).ThenInclude(registration => registration.Exam)
            .FirstOrDefaultAsync(item => item.Id == id);
        return result is null ? NotFound() : View(BuildForm(result.Registration, result.AttemptNumber, result));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ExamResultFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var result = await db.ExamResults
            .Include(item => item.Registration).ThenInclude(registration => registration.Student)
            .Include(item => item.Registration).ThenInclude(registration => registration.Exam)
            .FirstOrDefaultAsync(item => item.Id == id);
        if (result is null)
        {
            return NotFound();
        }
        if (model.Score > result.Registration.Exam.MaximumScore)
        {
            ModelState.AddModelError(nameof(model.Score),
                $"Điểm không được vượt thang điểm {result.Registration.Exam.MaximumScore:0.##}.");
        }
        if (!ModelState.IsValid)
        {
            return View(BuildForm(result.Registration, result.AttemptNumber, submitted: model));
        }

        result.Score = model.Score;
        result.Note = string.IsNullOrWhiteSpace(model.Note) ? null : model.Note.Trim();
        result.RecordedAt = DateTime.Now;
        activityLog.Add(
            "Cập nhật kết quả thi",
            $"{result.Registration.Student.StudentCode} / {result.Registration.Exam.ExamCode} / lần {result.AttemptNumber}");
        await db.SaveChangesAsync();
        TempData["Success"] = "Đã cập nhật kết quả thi.";
        return RedirectToAction(nameof(Index));
    }

    private Task<ExamRegistration?> LoadRegistrationAsync(int registrationId) =>
        db.ExamRegistrations.AsNoTracking()
            .Include(registration => registration.Student)
            .Include(registration => registration.Exam)
            .FirstOrDefaultAsync(registration => registration.Id == registrationId);

    private async Task<int> NextAttemptAsync(int registrationId)
    {
        var maxAttempt = await db.ExamResults
            .Where(result => result.ExamRegistrationId == registrationId)
            .Select(result => (int?)result.AttemptNumber)
            .MaxAsync();
        return (maxAttempt ?? 0) + 1;
    }

    private static ExamResultFormViewModel BuildForm(
        ExamRegistration registration,
        int attemptNumber,
        ExamResult? result = null,
        ExamResultFormViewModel? submitted = null) => new()
    {
        Id = result?.Id,
        RegistrationId = registration.Id,
        StudentName = registration.Student.FullName,
        StudentCode = registration.Student.StudentCode,
        ExamName = registration.Exam.Name,
        ExamCode = registration.Exam.ExamCode,
        MaximumScore = registration.Exam.MaximumScore,
        PassingScore = registration.Exam.PassingScore,
        AttemptNumber = attemptNumber,
        Score = submitted?.Score ?? result?.Score ?? 0,
        Note = submitted?.Note ?? result?.Note
    };
}
