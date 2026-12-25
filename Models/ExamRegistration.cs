using System.ComponentModel.DataAnnotations;

namespace DemoMVC.Models;

public class ExamRegistration
{
    public int Id { get; set; }

    public int ExamId { get; set; }
    public Exam Exam { get; set; } = null!;

    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;

    public DateTime RegisteredAt { get; set; } = DateTime.Now;

    public ICollection<ExamResult> Results { get; set; } = [];
}
