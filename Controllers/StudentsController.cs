using DemoMVC.Data;
using DemoMVC.Models;
using DemoMVC.Services;
using DemoMVC.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DemoMVC.Controllers;

[Authorize(Roles = "Administrator")]
public class StudentsController(
    ApplicationDbContext db,
    ActivityLogService activityLog) : Controller
{
    private const int PageSize = 10;

    public async Task<IActionResult> Index(
        string? q,
        string? faculty,
        string? className,
        string? cohort,
        string? sort,
        int page = 1)
    {
        var query = db.Students.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var search = q.Trim().ToLower();
            query = query.Where(student =>
                student.StudentCode.ToLower().Contains(search) ||
                student.FullName.ToLower().Contains(search));
        }
        if (!string.IsNullOrWhiteSpace(faculty))
        {
            query = query.Where(student => student.Faculty == faculty);
        }
        if (!string.IsNullOrWhiteSpace(className))
        {
            query = query.Where(student => student.ClassName == className);
        }
        if (!string.IsNullOrWhiteSpace(cohort))
        {
            query = query.Where(student => student.Cohort == cohort);
        }

        query = sort switch
        {
            "code" => query.OrderBy(student => student.StudentCode),
            "faculty" => query.OrderBy(student => student.Faculty).ThenBy(student => student.FullName),
            _ => query.OrderBy(student => student.FullName)
        };

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);
        var model = new PagedResult<Student>
        {
            Items = await query.Skip((page - 1) * PageSize).Take(PageSize).ToListAsync(),
            Page = page,
            PageSize = PageSize,
            TotalItems = total
        };

        ViewBag.Query = q;
        ViewBag.Faculty = faculty;
        ViewBag.ClassName = className;
        ViewBag.Cohort = cohort;
        ViewBag.Sort = sort;
        ViewBag.Pagination = new PaginationViewModel
        {
            Page = model.Page,
            TotalPages = model.TotalPages,
            RouteValues = new Dictionary<string, string?>
            {
                ["q"] = q,
                ["faculty"] = faculty,
                ["className"] = className,
                ["cohort"] = cohort,
                ["sort"] = sort
            }
        };
        ViewBag.Faculties = await db.Students.AsNoTracking()
            .Select(student => student.Faculty).Distinct().OrderBy(value => value).ToListAsync();
        ViewBag.Classes = await db.Students.AsNoTracking()
            .Select(student => student.ClassName).Distinct().OrderBy(value => value).ToListAsync();
        ViewBag.Cohorts = await db.Students.AsNoTracking()
            .Select(student => student.Cohort).Distinct().OrderBy(value => value).ToListAsync();
        return View(model);
    }

    public IActionResult Create()
    {
        SetFormOptions();
        return View(new StudentFormViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(StudentFormViewModel model)
    {
        await ValidateStudentAsync(model);
        if (!ModelState.IsValid)
        {
            SetFormOptions();
            return View(model);
        }

        var student = new Student();
        Apply(model, student);
        db.Students.Add(student);
        activityLog.Add("Thêm sinh viên", $"{student.StudentCode} - {student.FullName}");
        await db.SaveChangesAsync();
        TempData["Success"] = "Đã thêm sinh viên.";
        return RedirectToAction(nameof(Details), new { id = student.Id });
    }

    public async Task<IActionResult> Details(int id)
    {
        var student = await db.Students.AsNoTracking()
            .Include(item => item.ExamRegistrations)
                .ThenInclude(registration => registration.Exam)
            .Include(item => item.ExamRegistrations)
                .ThenInclude(registration => registration.Results)
            .AsSplitQuery()
            .FirstOrDefaultAsync(item => item.Id == id);
        return student is null ? NotFound() : View(student);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var student = await db.Students.FindAsync(id);
        if (student is null)
        {
            return NotFound();
        }

        SetFormOptions();
        return View(new StudentFormViewModel
        {
            Id = student.Id,
            StudentCode = student.StudentCode,
            FullName = student.FullName,
            BirthDate = student.BirthDate,
            Gender = student.Gender,
            Faculty = student.Faculty,
            ClassName = student.ClassName,
            Cohort = student.Cohort,
            Email = student.Email,
            PhoneNumber = student.PhoneNumber
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, StudentFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        await ValidateStudentAsync(model, id);
        if (!ModelState.IsValid)
        {
            SetFormOptions();
            return View(model);
        }

        var student = await db.Students.FindAsync(id);
        if (student is null)
        {
            return NotFound();
        }

        Apply(model, student);
        activityLog.Add("Cập nhật sinh viên", $"{student.StudentCode} - {student.FullName}");
        await db.SaveChangesAsync();
        TempData["Success"] = "Đã cập nhật thông tin sinh viên.";
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var student = await db.Students.AsNoTracking()
            .Include(item => item.ExamRegistrations)
            .FirstOrDefaultAsync(item => item.Id == id);
        return student is null ? NotFound() : View(student);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var student = await db.Students
            .Include(item => item.ExamRegistrations)
            .FirstOrDefaultAsync(item => item.Id == id);
        if (student is null)
        {
            return NotFound();
        }
        if (student.ExamRegistrations.Count != 0)
        {
            TempData["Error"] = "Không thể xóa sinh viên đã được xếp vào kỳ thi. Hãy giữ lịch sử dự thi để bảo toàn dữ liệu.";
            return RedirectToAction(nameof(Details), new { id });
        }

        activityLog.Add("Xóa sinh viên", $"{student.StudentCode} - {student.FullName}");
        db.Students.Remove(student);
        await db.SaveChangesAsync();
        TempData["Success"] = "Đã xóa sinh viên.";
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidateStudentAsync(StudentFormViewModel model, int? excludedId = null)
    {
        model.StudentCode = (model.StudentCode ?? string.Empty).Trim().ToUpperInvariant();
        if (await db.Students.AnyAsync(student =>
                student.StudentCode == model.StudentCode &&
                (!excludedId.HasValue || student.Id != excludedId.Value)))
        {
            ModelState.AddModelError(nameof(model.StudentCode), "Mã sinh viên đã tồn tại.");
        }
        if (model.BirthDate.HasValue && model.BirthDate.Value.Date > DateTime.Today)
        {
            ModelState.AddModelError(nameof(model.BirthDate), "Ngày sinh không thể ở tương lai.");
        }
    }

    private static void Apply(StudentFormViewModel source, Student target)
    {
        target.StudentCode = source.StudentCode.Trim().ToUpperInvariant();
        target.FullName = source.FullName.Trim();
        target.BirthDate = source.BirthDate?.Date;
        target.Gender = source.Gender.Trim();
        target.Faculty = source.Faculty.Trim();
        target.ClassName = source.ClassName.Trim();
        target.Cohort = source.Cohort.Trim();
        target.Email = string.IsNullOrWhiteSpace(source.Email) ? null : source.Email.Trim();
        target.PhoneNumber = string.IsNullOrWhiteSpace(source.PhoneNumber) ? null : source.PhoneNumber.Trim();
    }

    private void SetFormOptions()
    {
        ViewBag.Genders = new[] { "Nam", "Nữ", "Khác" };
    }
}
