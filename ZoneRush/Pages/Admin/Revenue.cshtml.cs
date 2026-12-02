using Microsoft.AspNetCore.Mvc;
using ZoneRush.Data;
using ZoneRush.Infrastructure;

namespace ZoneRush.Pages.Admin;

/// <summary>3.3d Where did the money of this day come from, and how much did the platform earn? (Daily_Revenue_Report)</summary>
public class RevenueModel : AdminPage
{
    [BindProperty(SupportsGet = true)] public DateOnly? Day { get; set; }
    public List<Row> Rows { get; set; } = [];
    public List<Row> Days { get; set; } = [];

    public async Task OnGetAsync()
    {
        Days = await Db.Query("SELECT TOP 12 * FROM t58_OrderDays ORDER BY order_day DESC");
        // Default: today if there are orders today, else the latest day that has orders.
        Day ??= Days.Any(d => DateOnly.FromDateTime(d.T("order_day")!.Value) == Today) || !Days.Any()
            ? Today
            : DateOnly.FromDateTime(Days[0].T("order_day")!.Value);
        Rows = await Db.Query("SELECT * FROM dbo.Daily_Revenue_Report(@d) ORDER BY zone_name, business_type", new { d = Day });
    }
}
