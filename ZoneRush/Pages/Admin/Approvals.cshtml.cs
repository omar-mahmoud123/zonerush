using Microsoft.AspNetCore.Mvc;
using ZoneRush.Data;
using ZoneRush.Infrastructure;

namespace ZoneRush.Pages.Admin;

/// <summary>3.2b businesses awaiting approval (PendingBusinessApprovals) with Approve_Business / Reject_Business.</summary>
public class ApprovalsModel : AdminPage
{
    public List<Row> Pending { get; set; } = [];

    public async Task OnGetAsync()
    {
        await LoadMe();
        Pending = await Db.Query("SELECT * FROM PendingBusinessApprovals ORDER BY business_id");
        if (MyZone != null) Pending = Pending.OrderBy(p => p.S("zone_name") == MyZone ? 0 : 1).ToList();
    }

    private async Task<IActionResult> Decide(int businessId, bool approve)
    {
        await LoadMe();
        var b = await Db.One("SELECT * FROM allBusinessProfiles WHERE business_id = @b", new { b = businessId });
        var name = b?.S("business_name") ?? "The business";
        var rc = await Db.Exec(approve ? "Approve_Business" : "Reject_Business", new { business_id = businessId, admin_id = Uid });
        Report(rc, approve ? $"{name} is approved and can now take orders in {b?.S("zone_name")}." : $"{name} was rejected. The partner can register it again with new details.", new()
        {
            [-1] = "We couldn't find that business. Refresh the page.",
            [-3] = $"{name} is in {b?.S("zone_name")}, outside your zone ({MyZone}). Only that zone's admin or a Super Admin can decide on it.",
            [-4] = $"{name} is no longer waiting for approval (it is {b?.S("status")}). Refresh the page to see the current list."
        });
        return RedirectToPage();
    }

    public Task<IActionResult> OnPostApproveAsync(int businessId) => Decide(businessId, true);
    public Task<IActionResult> OnPostRejectAsync(int businessId) => Decide(businessId, false);
}
