using System.ComponentModel.DataAnnotations;

namespace DemoMVC.Models;

public class ExamResult
{
    public int Id { get; set; }

    public int ExamRegistrationId { get; set; }
    public ExamRegistration Registration { get; set; } = null!;

    [Range(1, int.MaxValue)]
    public int AttemptNumber { get; set; }

    [Range(0, 1000000)]
    public decimal Score { get; set; }

    [StringLength(1000)]
    public string? Note { get; set; }

    public DateTime RecordedAt { get; set; } = DateTime.Now;
}
