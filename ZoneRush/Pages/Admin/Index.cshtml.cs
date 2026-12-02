using ZoneRush.Data;
using ZoneRush.Infrastructure;

namespace ZoneRush.Pages.Admin;

/// <summary>
/// Admin home (3.2a: name, role, zone) with the platform dashboard (3.3a):
/// Platform_Health_Snapshot (4.8.d) and the totals warning from Reconcile_Order_Totals (4.8.b).
/// </summary>
public class IndexModel : AdminPage
{
    public Row? Health { get; set; }
    public List<Row> Mismatches { get; set; } = [];
    public int Pending { get; set; }
    public int PendingMine { get; set; }
    public int Suspended { get; set; }
    public int Blacklisted { get; set; }
    public List<Row> Zones { get; set; } = [];

    public async Task OnGetAsync()
    {
        await LoadMe();
        Health = await Db.One("SELECT * FROM dbo.Platform_Health_Snapshot()");
        Mismatches = await Db.Query("SELECT * FROM dbo.Reconcile_Order_Totals() ORDER BY order_id");
        var pending = await Db.Query("SELECT * FROM PendingBusinessApprovals");
        Pending = pending.Count;
        PendingMine = MyZone == null ? Pending : pending.Count(p => p.S("zone_name") == MyZone);
        Suspended = (await Db.Query("SELECT business_id FROM h_SuspendedBusinesses")).Count;
        Blacklisted = (await Db.Query("SELECT customer_id FROM h_BlacklistedCustomers")).Count;
        Zones = await Db.Query("SELECT z.zone_id, z.zone_name, z.delivery_fee, b.business_count, d.delivery_count, d.avg_tracking_time FROM h_ZoneList z JOIN BusinessesPerZone b ON b.zone_id = z.zone_id JOIN ZoneDeliveryPerformance d ON d.zone_id = z.zone_id ORDER BY z.zone_name");
    }
}
