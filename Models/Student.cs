using System.ComponentModel.DataAnnotations;

namespace DemoMVC.Models;

public class Student
{
    public int Id { get; set; }

    [Required, StringLength(30)]
    public string StudentCode { get; set; } = string.Empty;

    [Required, StringLength(150)]
    public string FullName { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    public DateTime? BirthDate { get; set; }

    [Required, StringLength(20)]
    public string Gender { get; set; } = string.Empty;

    [Required, StringLength(120)]
    public string Faculty { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string ClassName { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string Cohort { get; set; } = string.Empty;

    [EmailAddress, StringLength(254)]
    public string? Email { get; set; }

    [Phone, StringLength(30)]
    public string? PhoneNumber { get; set; }

    public ICollection<ExamRegistration> ExamRegistrations { get; set; } = [];
}
