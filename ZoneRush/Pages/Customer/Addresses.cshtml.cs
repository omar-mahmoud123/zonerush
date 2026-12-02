using Microsoft.AspNetCore.Mvc;
using ZoneRush.Data;
using ZoneRush.Infrastructure;

namespace ZoneRush.Pages.Customer;

/// <summary>3.5b addresses: Add_Customer_Address, Update_Delete_Customer_Address, Change_Active_Address.</summary>
public class AddressesModel : CustomerPage
{
    public List<Row> Addresses { get; set; } = [];
    public List<Row> Zones { get; set; } = [];

    public async Task OnGetAsync()
    {
        Addresses = await Db.Query("SELECT * FROM dbo.h_MyAddresses(@id) ORDER BY is_active DESC, address_id", new { id = Uid });
        Zones = await Db.Query("SELECT * FROM h_ZoneList ORDER BY zone_name");
    }

    public async Task<IActionResult> OnPostAddAsync(string? description, int? zoneId)
    {
        var v = new Validate().Required(description, "Address").MaxLen(description, 150, "Address").Required(zoneId, "Zone");
        if (!v.Ok) { Fail(v.Error!); return RedirectToPage(); }
        var rc = await Db.Exec("Add_Customer_Address", new { customer_id = Uid, description, zone_id = zoneId });
        Report(rc, $"“{description}” is saved and is now your active address.", new()
        {
            [-1] = "Write the address and choose its zone from the list.",
            [-3] = "We couldn't find your customer account. Log out and log in again."
        });
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostEditAsync(int addressId, string? description, int? zoneId)
    {
        var v = new Validate().Required(description, "Address").MaxLen(description, 150, "Address").Required(zoneId, "Zone");
        if (!v.Ok) { Fail(v.Error!); return RedirectToPage(); }
        var rc = await Db.Exec("Update_Delete_Customer_Address",
            new { customer_id = Uid, address_id = addressId, description, zone_id = zoneId, action = "Update" });
        Report(rc, $"The address is updated to “{description}”.", new()
        {
            [-1] = "Write the address and choose its zone from the list.",
            [-3] = "That address isn't yours. Pick one from your list.",
            [-4] = "This address has an order on the way, so it can't be changed now. Try again after the order is delivered."
        });
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int addressId)
    {
        var a = await MyAddress(addressId);
        var rc = await Db.Exec("Update_Delete_Customer_Address",
            new { customer_id = Uid, address_id = addressId, description = (string?)null, zone_id = (int?)null, action = "Delete" });
        Report(rc, $"“{a?.S("description")}” was deleted." + (a?.B("is_active") == true ? " Your oldest remaining address is now active." : ""), new()
        {
            [-1] = "We couldn't find that address. Refresh the page.",
            [-3] = "That address isn't yours. Pick one from your list.",
            [-4] = "This address is used by your carts or orders, so it can't be deleted (your order history needs it). You can edit it instead."
        });
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostActivateAsync(int addressId)
    {
        var a = await MyAddress(addressId);
        var rc = await Db.Exec("Change_Active_Address", new { customer_id = Uid, new_address_id = addressId });
        Report(rc, $"“{a?.S("description")}” in {a?.S("zone_name")} is now your active address. You'll see the businesses of that zone.", new()
        {
            [-3] = "That address isn't yours. Pick one from your list."
        });
        return RedirectToPage();
    }
}
