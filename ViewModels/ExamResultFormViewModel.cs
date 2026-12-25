using System.ComponentModel.DataAnnotations;

namespace DemoMVC.ViewModels;

public class ExamResultFormViewModel
{
    public int? Id { get; set; }
    public int RegistrationId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string StudentCode { get; set; } = string.Empty;
    public string ExamName { get; set; } = string.Empty;
    public string ExamCode { get; set; } = string.Empty;
    public decimal MaximumScore { get; set; }
    public decimal PassingScore { get; set; }

    [Display(Name = "Lần thi"), Range(1, int.MaxValue)]
    public int AttemptNumber { get; set; }

    [Display(Name = "Điểm"), Range(0, 1000000)]
    public decimal Score { get; set; }

    [Display(Name = "Ghi chú"), StringLength(1000)]
    public string? Note { get; set; }
}
