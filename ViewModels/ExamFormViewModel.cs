using System.ComponentModel.DataAnnotations;

namespace DemoMVC.ViewModels;

public class ExamFormViewModel : IValidatableObject
{
    public int? Id { get; set; }

    [Display(Name = "Mã kỳ thi"), Required, StringLength(30)]
    public string ExamCode { get; set; } = string.Empty;

    [Display(Name = "Tên kỳ thi"), Required, StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Loại hình thi"), Required, StringLength(80)]
    public string ExamType { get; set; } = string.Empty;

    [Display(Name = "Ngày và giờ thi"), Required]
    public DateTime StartsAt { get; set; } = DateTime.Now.AddDays(1);

    [Display(Name = "Thời lượng (phút)"), Range(1, 1440)]
    public int DurationMinutes { get; set; } = 60;

    [Display(Name = "Địa điểm"), Required, StringLength(150)]
    public string Location { get; set; } = string.Empty;

    [Display(Name = "Mô tả"), StringLength(2000)]
    public string? Description { get; set; }

    [Display(Name = "Điểm tối đa"), Range(0, 1000000)]
    public decimal MaximumScore { get; set; }

    [Display(Name = "Ngưỡng đạt"), Range(0, 1000000)]
    public decimal PassingScore { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (MaximumScore <= 0)
        {
            yield return new ValidationResult(
                "Điểm tối đa phải lớn hơn 0.",
                [nameof(MaximumScore)]);
        }
        if (PassingScore > MaximumScore)
        {
            yield return new ValidationResult(
                "Ngưỡng đạt không được lớn hơn điểm tối đa.",
                [nameof(PassingScore)]);
        }
    }
}
