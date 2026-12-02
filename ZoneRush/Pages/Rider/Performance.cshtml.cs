using Microsoft.AspNetCore.Mvc;
using ZoneRush.Data;
using ZoneRush.Infrastructure;

namespace ZoneRush.Pages.Rider;

/// <summary>3.4g How much did I earn (My_Earnings), how fast am I (My_Delivery_History), how do customers rate me (My_Rating_Summary)?</summary>
public class PerformanceModel : AppPage
{
    [BindProperty(SupportsGet = true)] public DateOnly? From { get; set; }
    [BindProperty(SupportsGet = true)] public DateOnly? To { get; set; }
    public Row? Earnings { get; set; }
    public Row? Ratings { get; set; }
    public List<Row> History { get; set; } = [];

    public async Task OnGetAsync()
    {
        From ??= new DateOnly(DateTime.Today.Year, 1, 1);
        To ??= DateOnly.FromDateTime(DateTime.Today);
        if (From > To) { Fail("The start date must be on or before the end date. We swapped them for you."); (From, To) = (To, From); }
        Earnings = await Db.One("SELECT * FROM dbo.My_Earnings(@id, @f, @t)", new { id = Uid, f = From, t = To });
        Ratings = await Db.One("SELECT * FROM dbo.My_Rating_Summary(@id)", new { id = Uid });
        History = await Db.Query("SELECT * FROM dbo.My_Delivery_History(@id, @f, @t) ORDER BY assigned_at DESC", new { id = Uid, f = From, t = To });
    }
}
