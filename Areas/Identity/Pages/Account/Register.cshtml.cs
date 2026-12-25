using System.ComponentModel.DataAnnotations;
using System.Data;
using DemoMVC.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DemoMVC.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class RegisterModel(
    UserManager<IdentityUser> userManager,
    SignInManager<IdentityUser> signInManager,
    RoleManager<IdentityRole> roleManager,
    ApplicationDbContext db) : PageModel
{
    private const string AdministratorRole = "Administrator";

    [BindProperty]
    public InputModel Input { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public async Task<IActionResult> OnGetAsync(string? returnUrl = null)
    {
        ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Content("~/");
        if (await userManager.Users.AnyAsync())
        {
            TempData["Error"] = "Tài khoản quản trị đã được khởi tạo. Hãy đăng nhập.";
            return RedirectToPage("./Login", new { returnUrl = ReturnUrl });
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Content("~/");
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (await userManager.Users.AnyAsync())
        {
            await transaction.RollbackAsync();
            TempData["Error"] = "Tài khoản quản trị đã được khởi tạo. Hãy đăng nhập.";
            return RedirectToPage("./Login", new { returnUrl = ReturnUrl });
        }
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var email = Input.Email.Trim();
        if (!await roleManager.RoleExistsAsync(AdministratorRole))
        {
            var roleResult = await roleManager.CreateAsync(new IdentityRole(AdministratorRole));
            if (!roleResult.Succeeded)
            {
                AddIdentityErrors(roleResult);
                return Page();
            }
        }

        var user = new IdentityUser
        {
            UserName = email,
            Email = email
        };
        var result = await userManager.CreateAsync(user, Input.Password);
        if (!result.Succeeded)
        {
            AddIdentityErrors(result);
            return Page();
        }

        var roleAssignment = await userManager.AddToRoleAsync(user, AdministratorRole);
        if (!roleAssignment.Succeeded)
        {
            AddIdentityErrors(roleAssignment);
            return Page();
        }

        await transaction.CommitAsync();
        await signInManager.SignInAsync(user, isPersistent: false);
        return LocalRedirect(ReturnUrl);
    }

    private void AddIdentityErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            var message = error.Code switch
            {
                "DuplicateUserName" or "DuplicateEmail" => "Email này đã được đăng ký.",
                "PasswordTooShort" => "Mật khẩu phải có ít nhất 10 ký tự.",
                "PasswordRequiresDigit" => "Mật khẩu cần có ít nhất một chữ số.",
                "PasswordRequiresUpper" => "Mật khẩu cần có ít nhất một chữ hoa.",
                "PasswordRequiresLower" => "Mật khẩu cần có ít nhất một chữ thường.",
                "PasswordRequiresNonAlphanumeric" => "Mật khẩu cần có ít nhất một ký tự đặc biệt.",
                _ => error.Description
            };
            ModelState.AddModelError(string.Empty, message);
        }
    }

    public class InputModel
    {
        [Display(Name = "Email"), Required, EmailAddress, StringLength(254)]
        public string Email { get; set; } = string.Empty;

        [Display(Name = "Mật khẩu"), Required, DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Xác nhận mật khẩu"), Required, DataType(DataType.Password), Compare(nameof(Password), ErrorMessage = "Mật khẩu xác nhận không khớp.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
