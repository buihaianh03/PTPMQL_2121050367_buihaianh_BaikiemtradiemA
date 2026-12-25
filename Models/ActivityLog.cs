using System.ComponentModel.DataAnnotations;

namespace DemoMVC.Models;

public class ActivityLog
{
    public int Id { get; set; }

    [Required, StringLength(80)]
    public string Action { get; set; } = string.Empty;

    [Required, StringLength(300)]
    public string Details { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
