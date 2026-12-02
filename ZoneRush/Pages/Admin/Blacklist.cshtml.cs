using Microsoft.AspNetCore.Mvc;
using ZoneRush.Data;
using ZoneRush.Infrastructure;

namespace ZoneRush.Pages.Admin;

/// <summary>3.2f blacklist a customer with a reason (Blacklist_Customer) and lift a blacklist I set (Lift_Customer_Blacklist).</summary>
public class BlacklistModel : AdminPage
{
    public List<Row> Customers { get; set; } = [];
    public List<Row> Blacklisted { get; set; } = [];

    public async Task OnGetAsync()
    {
        await LoadMe();
        Customers = await Db.Query("SELECT * FROM h_CustomerList WHERE account_status <> 'Blacklisted' ORDER BY customer_name");
        Blacklisted = await Db.Query("SELECT * FROM h_BlacklistedCustomers ORDER BY customer_name");
    }

    public async Task<IActionResult> OnPostAsync(int? customerId, string? reason)
    {
        await LoadMe();
        var v = new Validate().Required(customerId, "Customer").Required(reason, "Reason").MaxLen(reason, 255, "Reason");
        if (!v.Ok) { Fail(v.Error!); return RedirectToPage(); }
        var c = await Db.One("SELECT * FROM h_CustomerList WHERE customer_id = @c", new { c = customerId });
        var rc = await Db.Exec("Blacklist_Customer", new { customer_id = customerId, admin_id = Uid, reason });
        Report(rc, $"{c?.S("customer_name")} is blacklisted. Their open orders were cancelled and refunded, and their unused vouchers removed.", new()
        {
            [-1] = "Choose a customer and write the reason.",
            [-3] = $"{c?.S("customer_name")} has no address in your zone ({MyZone}), so only a Super Admin or their zone's admin can blacklist them.",
            [-4] = $"{c?.S("customer_name")} is already blacklisted."
        });
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostLiftAsync(int customerId)
    {
        var b = await Db.One("SELECT * FROM h_BlacklistedCustomers WHERE customer_id = @c", new { c = customerId });
        var rc = await Db.Exec("Lift_Customer_Blacklist", new { customer_id = customerId, admin_id = Uid });
        Report(rc, $"{b?.S("customer_name")} can use ZoneRush again.", new()
        {
            [-3] = $"Only {b?.S("blacklisted_by")}, who set this blacklist, can lift it.",
            [-4] = "This customer is not blacklisted any more. Refresh the page."
        });
        return RedirectToPage();
    }
}
