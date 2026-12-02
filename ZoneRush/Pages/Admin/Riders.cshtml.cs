using Microsoft.AspNetCore.Mvc;
using ZoneRush.Data;
using ZoneRush.Infrastructure;

namespace ZoneRush.Pages.Admin;

/// <summary>3.3e Who are the best riders of a period (TopRiders), and who is falling behind (RiderPerformanceSummary)?</summary>
public class RidersModel : AdminPage
{
    [BindProperty(SupportsGet = true)] public DateOnly? From { get; set; }
    [BindProperty(SupportsGet = true)] public DateOnly? To { get; set; }
    public List<Row> Top { get; set; } = [];
    public List<Row> All { get; set; } = [];
    public HashSet<int> Behind { get; set; } = [];

    public async Task OnGetAsync()
    {
        await LoadMe();
        From ??= YearStart; To ??= Today;
        if (From > To) { Fail("The start date must be on or before the end date. We swapped them for you."); (From, To) = (To, From); }
        Top = await Db.Query("SELECT * FROM dbo.TopRiders(@f, @t) ORDER BY rider_rank", new { f = From, t = To });
        All = await Db.Query("SELECT * FROM RiderPerformanceSummary ORDER BY completed_deliveries DESC, avg_rating DESC");
        // Falling behind: rated below 3.5 on average, or fewer than half the average number of deliveries.
        var avg = All.Count == 0 ? 0 : All.Average(r => r.I("completed_deliveries"));
        Behind = All.Where(r => (r.DN("avg_rating") is decimal a && a < 3.5m) || r.I("completed_deliveries") < avg / 2)
                    .Select(r => r.I("rider_id")).ToHashSet();
    }
}
