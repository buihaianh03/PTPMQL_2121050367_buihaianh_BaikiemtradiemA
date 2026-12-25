using DemoMVC.Data;
using DemoMVC.Models;

namespace DemoMVC.Services;

public class ActivityLogService(ApplicationDbContext db)
{
    public void Add(string action, string details)
    {
        db.ActivityLogs.Add(new ActivityLog
        {
            Action = action,
            Details = details
        });
    }
}
