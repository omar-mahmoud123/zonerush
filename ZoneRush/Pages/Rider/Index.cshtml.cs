using Microsoft.AspNetCore.Mvc;
using ZoneRush.Data;
using ZoneRush.Infrastructure;

namespace ZoneRush.Pages.Rider;

/// <summary>
/// Rider home: profile and availability (h_RiderProfile, Set_Rider_Availability 4.7.a) and
/// 3.4f my active deliveries, "what do I do next?" (My_Active_Deliveries, Mark_Picked_Up, Mark_Delivered).
/// </summary>
public class IndexModel : AppPage
{
    public Row? Profile { get; set; }
    public List<Row> Deliveries { get; set; } = [];
    public Row? Today { get; set; }

    public async Task OnGetAsync()
    {
        Profile = await Db.One("SELECT * FROM dbo.h_RiderProfile(@id)", new { id = Uid });
        Deliveries = await Db.Query("SELECT * FROM dbo.My_Active_Deliveries(@id) ORDER BY CASE status WHEN 'Picked Up' THEN 0 ELSE 1 END, assigned_at", new { id = Uid });
        var today = DateOnly.FromDateTime(DateTime.Today);
        Today = await Db.One("SELECT * FROM dbo.My_Earnings(@id, @d, @d)", new { id = Uid, d = today });
    }

    public async Task<IActionResult> OnPostAvailabilityAsync(bool isAvailable)
    {
        var rc = await Db.Exec("Set_Rider_Availability", new { rider_id = Uid, is_available = isAvailable });
        Report(rc, isAvailable ? "You're online. New orders in your zone can be assigned to you." : "You're offline. You won't get new orders, but finish the ones you have.", new()
        {
            [-3] = "We couldn't find your rider account. Log out and log in again."
        });
        return RedirectToPage();
    }

    private async Task<Row?> MyDelivery(int deliveryId) =>
        await Db.One("SELECT * FROM dbo.My_Active_Deliveries(@id) WHERE delivery_id = @d", new { id = Uid, d = deliveryId });

    public async Task<IActionResult> OnPostPickedUpAsync(int deliveryId)
    {
        var d = await MyDelivery(deliveryId);
        if (d == null) { Fail("That delivery isn't one of your active deliveries. Refresh the page."); return RedirectToPage(); }
        var rc = await Db.Exec("Mark_Picked_Up", new { delivery_id = deliveryId });
        Report(rc, $"Picked up from {d.S("business_name")}. Next: deliver it to {d.S("customer_name")} at {d.S("address_description")}.", new()
        {
            [-1] = "We couldn't find that delivery. Refresh the page.",
            [-4] = "This delivery can't be picked up now: it was already picked up or the order was cancelled. Refresh the page."
        });
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeliveredAsync(int deliveryId)
    {
        var d = await MyDelivery(deliveryId);
        if (d == null) { Fail("That delivery isn't one of your active deliveries. Refresh the page."); return RedirectToPage(); }
        var rc = await Db.Exec("Mark_Delivered", new { delivery_id = deliveryId });
        Report(rc, $"Delivered to {d.S("customer_name")}. Great job!", new()
        {
            [-1] = "We couldn't find that delivery. Refresh the page.",
            [-4] = "Mark the delivery as picked up before marking it delivered."
        });
        return RedirectToPage();
    }
}
