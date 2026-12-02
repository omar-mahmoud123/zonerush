using Microsoft.AspNetCore.Mvc;
using ZoneRush.Infrastructure;

namespace ZoneRush.Pages;

[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
[IgnoreAntiforgeryToken]
public class ErrorModel : AppPage
{
    public string Detail { get; set; } = "Something unexpected happened on our side. Go back and try again.";

    public void OnGet()
    {
        if (TempData["error_detail"] is string d) Detail = d;
    }
}
