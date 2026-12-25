using DemoMVC.Data;
using DemoMVC.Models;
using DemoMVC.Services;
using DemoMVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DemoMVC.Controllers;

[Authorize(Roles = "Administrator")]
public class ExamsController(
    ApplicationDbContext db,
    ActivityLogService activityLog) : Controller
{
    private const int PageSize = 10;

    public async Task<IActionResult> Index(string? q, string? examType, string? status, int page = 1)
    {
        var now = DateTime.Now;
        var query = db.Exams.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var search = q.Trim().ToLower();
            query = query.Where(exam =>
                exam.ExamCode.ToLower().Contains(search) ||
                exam.Name.ToLower().Contains(search));
        }
        if (!string.IsNullOrWhiteSpace(examType))
        {
            query = query.Where(exam => exam.ExamType == examType);
        }
        query = status switch
        {
            "upcoming" => query.Where(exam => exam.StartsAt > now),
            "ongoing" => query.Where(exam => exam.StartsAt <= now && exam.EndsAt > now),
            "finished" => query.Where(exam => exam.EndsAt <= now),
            _ => query
        };

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);
        var model = new PagedResult<Exam>
        {
            Items = await query.Include(exam => exam.Registrations)
                .OrderByDescending(exam => exam.StartsAt)
                .Skip((page - 1) * PageSize).Take(PageSize).ToListAsync(),
            Page = page,
            PageSize = PageSize,
            TotalItems = total
        };
        ViewBag.Query = q;
        ViewBag.ExamType = examType;
        ViewBag.Status = status;
        ViewBag.Pagination = new PaginationViewModel
        {
            Page = model.Page,
            TotalPages = model.TotalPages,
            RouteValues = new Dictionary<string, string?>
            {
                ["q"] = q,
                ["examType"] = examType,
                ["status"] = status
            }
        };
        ViewBag.ExamTypes = await db.Exams.AsNoTracking()
            .Select(exam => exam.ExamType).Distinct().OrderBy(value => value).ToListAsync();
        ViewBag.Now = now;
        return View(model);
    }

    public IActionResult Create() => View(new ExamFormViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ExamFormViewModel model)
    {
        await ValidateExamAsync(model);
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var exam = new Exam();
        Apply(model, exam);
        db.Exams.Add(exam);
        activityLog.Add("Tạo kỳ thi", $"{exam.ExamCode} - {exam.Name}");
        await db.SaveChangesAsync();
        TempData["Success"] = "Đã tạo kỳ thi.";
        return RedirectToAction(nameof(Details), new { id = exam.Id });
    }

    public async Task<IActionResult> Details(int id)
    {
        var exam = await db.Exams.AsNoTracking()
            .Include(item => item.Registrations)
                .ThenInclude(registration => registration.Student)
            .Include(item => item.Registrations)
                .ThenInclude(registration => registration.Results)
            .FirstOrDefaultAsync(item => item.Id == id);
        if (exam is null)
        {
            return NotFound();
        }

        ViewBag.Now = DateTime.Now;
        ViewBag.CandidateStudents = await db.Students.AsNoTracking()
            .Where(student => !db.ExamRegistrations.Any(registration =>
                registration.ExamId == id && registration.StudentId == student.Id))
            .OrderBy(student => student.StudentCode)
            .ToListAsync();
        return View(exam);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var exam = await db.Exams.FindAsync(id);
        if (exam is null)
        {
            return NotFound();
        }

        return View(ToForm(exam));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ExamFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }
        await ValidateExamAsync(model, id);
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var exam = await db.Exams.FindAsync(id);
        if (exam is null)
        {
            return NotFound();
        }

        Apply(model, exam);
        activityLog.Add("Cập nhật kỳ thi", $"{exam.ExamCode} - {exam.Name}");
        await db.SaveChangesAsync();
        TempData["Success"] = "Đã cập nhật kỳ thi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var exam = await db.Exams.AsNoTracking()
            .Include(item => item.Registrations)
            .FirstOrDefaultAsync(item => item.Id == id);
        return exam is null ? NotFound() : View(exam);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var exam = await db.Exams
            .Include(item => item.Registrations)
            .FirstOrDefaultAsync(item => item.Id == id);
        if (exam is null)
        {
            return NotFound();
        }
        if (exam.Registrations.Count != 0)
        {
            TempData["Error"] = "Không thể xóa kỳ thi đã có sinh viên đăng ký; dữ liệu kết quả được giữ nguyên để bảo toàn lịch sử.";
            return RedirectToAction(nameof(Details), new { id });
        }

        activityLog.Add("Xóa kỳ thi", $"{exam.ExamCode} - {exam.Name}");
        db.Exams.Remove(exam);
        await db.SaveChangesAsync();
        TempData["Success"] = "Đã xóa kỳ thi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddStudents(int id, int[] studentIds)
    {
        if (!await db.Exams.AnyAsync(exam => exam.Id == id))
        {
            return NotFound();
        }

        var selectedIds = studentIds.Distinct().ToArray();
        if (selectedIds.Length == 0)
        {
            TempData["Error"] = "Hãy chọn ít nhất một sinh viên.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var students = await db.Students
            .Where(student => selectedIds.Contains(student.Id))
            .OrderBy(student => student.StudentCode)
            .ToListAsync();
        if (students.Count != selectedIds.Length)
        {
            TempData["Error"] = "Một hoặc nhiều sinh viên được chọn không còn tồn tại. Hãy tải lại danh sách.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var alreadyRegistered = await db.ExamRegistrations
            .Where(registration => registration.ExamId == id)
            .Select(registration => registration.StudentId)
            .ToListAsync();
        var newStudents = students
            .Where(student => !alreadyRegistered.Contains(student.Id))
            .ToList();
        if (newStudents.Count == 0)
        {
            TempData["Error"] = "Các sinh viên đã chọn đều thuộc danh sách dự thi.";
            return RedirectToAction(nameof(Details), new { id });
        }

        foreach (var student in newStudents)
        {
            db.ExamRegistrations.Add(new ExamRegistration
            {
                ExamId = id,
                StudentId = student.Id
            });
        }
        activityLog.Add(
            "Thêm danh sách dự thi",
            $"Kỳ thi #{id}: thêm {newStudents.Count} sinh viên");
        await db.SaveChangesAsync();
        TempData["Success"] = $"Đã thêm {newStudents.Count} sinh viên vào danh sách dự thi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveStudent(int id, int registrationId)
    {
        var registration = await db.ExamRegistrations
            .Include(item => item.Results)
            .Include(item => item.Student)
            .FirstOrDefaultAsync(item => item.Id == registrationId && item.ExamId == id);
        if (registration is null)
        {
            return NotFound();
        }
        if (registration.Results.Count != 0)
        {
            TempData["Error"] = "Không thể gỡ sinh viên đã có kết quả thi.";
            return RedirectToAction(nameof(Details), new { id });
        }

        db.ExamRegistrations.Remove(registration);
        activityLog.Add("Gỡ sinh viên khỏi kỳ thi", $"{registration.Student.StudentCode}, kỳ thi #{id}");
        await db.SaveChangesAsync();
        TempData["Success"] = "Đã gỡ sinh viên khỏi danh sách dự thi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task ValidateExamAsync(ExamFormViewModel model, int? excludedId = null)
    {
        model.ExamCode = (model.ExamCode ?? string.Empty).Trim().ToUpperInvariant();
        if (await db.Exams.AnyAsync(exam =>
                exam.ExamCode == model.ExamCode &&
                (!excludedId.HasValue || exam.Id != excludedId.Value)))
        {
            ModelState.AddModelError(nameof(model.ExamCode), "Mã kỳ thi đã tồn tại.");
        }
        if (model.StartsAt == default)
        {
            ModelState.AddModelError(nameof(model.StartsAt), "Hãy nhập ngày và giờ thi.");
        }
    }

    private static void Apply(ExamFormViewModel source, Exam target)
    {
        target.ExamCode = source.ExamCode.Trim().ToUpperInvariant();
        target.Name = source.Name.Trim();
        target.ExamType = source.ExamType.Trim();
        target.StartsAt = DateTime.SpecifyKind(source.StartsAt, DateTimeKind.Local);
        target.DurationMinutes = source.DurationMinutes;
        target.EndsAt = target.StartsAt.AddMinutes(source.DurationMinutes);
        target.Location = source.Location.Trim();
        target.Description = string.IsNullOrWhiteSpace(source.Description) ? null : source.Description.Trim();
        target.MaximumScore = source.MaximumScore;
        target.PassingScore = source.PassingScore;
    }

    private static ExamFormViewModel ToForm(Exam exam) => new()
    {
        Id = exam.Id,
        ExamCode = exam.ExamCode,
        Name = exam.Name,
        ExamType = exam.ExamType,
        StartsAt = exam.StartsAt,
        DurationMinutes = exam.DurationMinutes,
        Location = exam.Location,
        Description = exam.Description,
        MaximumScore = exam.MaximumScore,
        PassingScore = exam.PassingScore
    };
}
