namespace DemoMVC.ViewModels;

public class PaginationViewModel
{
    public int Page { get; init; }
    public int TotalPages { get; init; }
    public Dictionary<string, string?> RouteValues { get; init; } = [];
}
