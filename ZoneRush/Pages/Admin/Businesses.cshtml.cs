using Microsoft.AspNetCore.Mvc;
using ZoneRush.Data;
using ZoneRush.Infrastructure;

namespace ZoneRush.Pages.Admin;

/// <summary>
/// 3.2c browse all business profiles by status and type (allBusinessProfiles); suspend an Active one
/// with a reason (Suspend_Business) and reinstate a Suspended one (Reinstate_Business, Super Admin only).
/// </summary>
public class BusinessesModel : AdminPage
{
    [BindProperty(SupportsGet = true)] public string? Status { get; set; }
    [BindProperty(SupportsGet = true)] public string? Type { get; set; }

    public List<Row> All { get; set; } = [];
    public List<Row> Shown { get; set; } = [];
    public Dictionary<int, string> Reasons { get; set; } = [];

    public static readonly string[] Statuses = ["Active", "Pending", "Suspended", "Rejected"];
    public static readonly string[] Types = ["Restaurant", "Pharmacy"];

    public async Task OnGetAsync()
    {
        await LoadMe();
        All = await Db.Query("SELECT * FROM allBusinessProfiles ORDER BY business_name");
        Shown = All.Where(b => (string.IsNullOrEmpty(Status) || b.S("status") == Status)
                            && (string.IsNullOrEmpty(Type) || b.S("business_type") == Type)).ToList();
        Reasons = (await Db.Query("SELECT * FROM h_SuspendedBusinesses"))
            .ToDictionary(r => r.I("business_id"), r => r.S("suspension_reason"));
    }

    public async Task<IActionResult> OnPostSuspendAsync(int businessId, string? reason)
    {
        await LoadMe();
        var v = new Validate().Required(reason, "Reason").MaxLen(reason, 255, "Reason");
        if (!v.Ok) { Fail(v.Error!); return Back(); }
        var b = await Db.One("SELECT * FROM allBusinessProfiles WHERE business_id = @b", new { b = businessId });
        var name = b?.S("business_name") ?? "The business";
        var rc = await Db.Exec("Suspend_Business", new { business_id = businessId, admin_id = Uid, reason });
        Report(rc, $"{name} is suspended. Its products are hidden and its open order parts were cancelled and refunded.", new()
        {
            [-1] = "Write the reason for the suspension, then try again.",
            [-3] = $"{name} is in {b?.S("zone_name")}, outside your zone ({MyZone}). Only that zone's admin or a Super Admin can suspend it.",
            [-4] = $"Only Active businesses can be suspended, and {name} is {b?.S("status")}."
        });
        return Back();
    }

    public async Task<IActionResult> OnPostReinstateAsync(int businessId)
    {
        if (!RequireSuper()) return Back();
        var b = await Db.One("SELECT * FROM allBusinessProfiles WHERE business_id = @b", new { b = businessId });
        var name = b?.S("business_name") ?? "The business";
        var rc = await Db.Exec("Reinstate_Business", new { business_id = businessId, super_admin_id = Uid });
        Report(rc, $"{name} is active again. The partner can now turn its products back on.", new()
        {
            [-1] = "We couldn't find that business. Refresh the page.",
            [-3] = "Only a Super Admin can reinstate a business.",
            [-4] = $"Only Suspended businesses can be reinstated, and {name} is {b?.S("status")}."
        });
        return Back();
    }
}
