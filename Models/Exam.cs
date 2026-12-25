using System.ComponentModel.DataAnnotations;

namespace DemoMVC.Models;

public class Exam
{
    public int Id { get; set; }

    [Required, StringLength(30)]
    public string ExamCode { get; set; } = string.Empty;

    [Required, StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(80)]
    public string ExamType { get; set; } = string.Empty;

    [Required]
    public DateTime StartsAt { get; set; }

    [Required]
    public DateTime EndsAt { get; set; }

    [Range(1, 1440)]
    public int DurationMinutes { get; set; }

    [Required, StringLength(150)]
    public string Location { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    [Range(0, 1000000)]
    public decimal MaximumScore { get; set; }

    [Range(0, 1000000)]
    public decimal PassingScore { get; set; }

    public ICollection<ExamRegistration> Registrations { get; set; } = [];

    public string StatusAt(DateTime now)
    {
        if (now < StartsAt)
        {
            return "Sắp diễn ra";
        }

        return now < EndsAt
            ? "Đang diễn ra"
            : "Đã kết thúc";
    }
}
