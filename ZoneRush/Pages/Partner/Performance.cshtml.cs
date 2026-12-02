using Microsoft.AspNetCore.Mvc;
using ZoneRush.Data;
using ZoneRush.Infrastructure;

namespace ZoneRush.Pages.Partner;

/// <summary>
/// 3.4d Which products bring my revenue in a period (BusinessSalesReport), and what do customers
/// think of me (BusinessFeedbackOverview)?
/// </summary>
public class PerformanceModel : PartnerPage
{
    [BindProperty(SupportsGet = true)] public DateOnly? From { get; set; }
    [BindProperty(SupportsGet = true)] public DateOnly? To { get; set; }
    public List<Row> Sales { get; set; } = [];
    public Row? Feedback { get; set; }

    public async Task OnGetAsync()
    {
        await LoadBiz();
        From ??= new DateOnly(DateTime.Today.Year, 1, 1);
        To ??= DateOnly.FromDateTime(DateTime.Today);
        if (From > To) { Fail("The start date must be on or before the end date. We swapped them for you."); (From, To) = (To, From); }
        if (Biz == null) return;
        Sales = await Db.Query("SELECT * FROM dbo.BusinessSalesReport(@b, @f, @t) ORDER BY revenue_per_product DESC", new { b = BizId, f = From, t = To });
        Feedback = await Db.One("SELECT * FROM dbo.BusinessFeedbackOverview(@b)", new { b = BizId });
    }
}
