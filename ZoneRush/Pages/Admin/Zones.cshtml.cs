using Microsoft.AspNetCore.Mvc;
using ZoneRush.Data;
using ZoneRush.Infrastructure;

namespace ZoneRush.Pages.Admin;

/// <summary>3.3b all zones with their delivery fees (h_ZoneList); Create_Zone and Update_Zone_Fee (Super Admin only).</summary>
public class ZonesModel : AdminPage
{
    public List<Row> Zones { get; set; } = [];

    public async Task OnGetAsync()
    {
        await LoadMe();
        Zones = await Db.Query(@"SELECT z.zone_id, z.zone_name, z.delivery_fee, b.business_count, d.delivery_count, d.avg_tracking_time
                                 FROM h_ZoneList z JOIN BusinessesPerZone b ON b.zone_id = z.zone_id
                                 JOIN ZoneDeliveryPerformance d ON d.zone_id = z.zone_id ORDER BY z.zone_name");
    }

    public async Task<IActionResult> OnPostCreateAsync(string? zoneName, decimal? fee)
    {
        if (!RequireSuper()) return RedirectToPage();
        var v = new Validate().Required(zoneName, "Zone name").MaxLen(zoneName, 50, "Zone name").NotNegative(fee, "Delivery fee");
        if (!v.Ok) { Fail(v.Error!); return RedirectToPage(); }
        var rc = await Db.Exec("Create_Zone", new { zone_name = zoneName, delivery_fee = fee, super_admin_id = Uid });
        Report(rc, $"The zone {zoneName?.Trim()} is created with a delivery fee of {Fmt.Money(fee)}.", new()
        {
            [-1] = "Write the zone name and a delivery fee of 0 or more.",
            [-2] = $"A zone called {zoneName?.Trim()} already exists. Choose another name.",
            [-3] = "Only a Super Admin can create zones."
        });
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostFeeAsync(int zoneId, decimal? fee, string? zoneName)
    {
        if (!RequireSuper()) return RedirectToPage();
        var v = new Validate().NotNegative(fee, "Delivery fee");
        if (!v.Ok) { Fail(v.Error!); return RedirectToPage(); }
        var rc = await Db.Exec("Update_Zone_Fee", new { zone_id = zoneId, new_fee = fee, super_admin_id = Uid });
        Report(rc, $"{zoneName}'s delivery fee is now {Fmt.Money(fee)} for new orders.", new()
        {
            [-1] = "Enter a delivery fee of 0 or more.",
            [-3] = "Only a Super Admin can change delivery fees."
        });
        return RedirectToPage();
    }
}
