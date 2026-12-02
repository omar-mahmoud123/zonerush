using Microsoft.AspNetCore.Mvc;
using ZoneRush.Data;
using ZoneRush.Infrastructure;

namespace ZoneRush.Pages.Admin;

/// <summary>
/// 3.3c Which zone is strongest and which needs help? Businesses (BusinessesPerZone), orders and
/// commission for a chosen range (ZoneOrderReport per zone) and delivery speed (ZoneDeliveryPerformance).
/// </summary>
public class ZoneComparisonModel : AdminPage
{
    [BindProperty(SupportsGet = true)] public DateOnly? From { get; set; }
    [BindProperty(SupportsGet = true)] public DateOnly? To { get; set; }

    public record ZoneRow(string Name, int Businesses, int Orders, decimal? AvgOrder, decimal Commission, int Deliveries, decimal? AvgMinutes);
    public List<ZoneRow> Zones { get; set; } = [];
    public ZoneRow? Strongest { get; set; }
    public ZoneRow? NeedsHelp { get; set; }

    public async Task OnGetAsync()
    {
        await LoadMe();
        From ??= YearStart; To ??= Today;
        if (From > To)
        {
            Fail("The start date must be on or before the end date. We swapped them for you.");
            (From, To) = (To, From);
        }
        var zones = await Db.Query(@"SELECT z.zone_id, z.zone_name, b.business_count, d.delivery_count, d.avg_tracking_time
                                     FROM h_ZoneList z JOIN BusinessesPerZone b ON b.zone_id = z.zone_id
                                     JOIN ZoneDeliveryPerformance d ON d.zone_id = z.zone_id ORDER BY z.zone_name");
        foreach (var z in zones)
        {
            var r = await Db.One("SELECT * FROM dbo.ZoneOrderReport(@z, @f, @t)", new { z = z.I("zone_id"), f = From, t = To });
            Zones.Add(new ZoneRow(z.S("zone_name"), z.I("business_count"), r?.I("number_of_orders") ?? 0, r?.DN("avg_order_total"),
                r?.D("platform_commission") ?? 0, z.I("delivery_count"), z.DN("avg_tracking_time")));
        }
        // Strongest: most orders, then most commission. Needs help: fewest orders, then slowest deliveries.
        Strongest = Zones.OrderByDescending(z => z.Orders).ThenByDescending(z => z.Commission).FirstOrDefault();
        NeedsHelp = Zones.Where(z => z != Strongest)
            .OrderBy(z => z.Orders).ThenBy(z => z.Businesses).ThenByDescending(z => z.AvgMinutes ?? 999).FirstOrDefault();
    }
}
