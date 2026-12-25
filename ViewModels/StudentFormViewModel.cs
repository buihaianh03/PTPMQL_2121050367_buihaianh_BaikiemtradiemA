using System.ComponentModel.DataAnnotations;

namespace DemoMVC.ViewModels;

public class StudentFormViewModel
{
    public int? Id { get; set; }

    [Display(Name = "Mã sinh viên"), Required, StringLength(30)]
    public string StudentCode { get; set; } = string.Empty;

    [Display(Name = "Họ và tên"), Required, StringLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Display(Name = "Ngày sinh"), DataType(DataType.Date)]
    public DateTime? BirthDate { get; set; }

    [Display(Name = "Giới tính"), Required]
    public string Gender { get; set; } = string.Empty;

    [Display(Name = "Khoa"), Required, StringLength(120)]
    public string Faculty { get; set; } = string.Empty;

    [Display(Name = "Lớp"), Required, StringLength(50)]
    public string ClassName { get; set; } = string.Empty;

    [Display(Name = "Khóa học"), Required, StringLength(20)]
    public string Cohort { get; set; } = string.Empty;

    [Display(Name = "Email"), EmailAddress, StringLength(254)]
    public string? Email { get; set; }

    [Display(Name = "Số điện thoại"), Phone, StringLength(30)]
    public string? PhoneNumber { get; set; }
}
