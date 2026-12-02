using Microsoft.AspNetCore.Mvc;
using ZoneRush.Data;
using ZoneRush.Infrastructure;

namespace ZoneRush.Pages.Admin;

/// <summary>3.2d (Super Admin only): Create_Admin and Assign_Admin_Zone, with all admins from h_AdminList.</summary>
public class AdminsModel : AdminPage
{
    public List<Row> Admins { get; set; } = [];
    public List<Row> Zones { get; set; } = [];

    public async Task OnGetAsync()
    {
        Admins = await Db.Query("SELECT * FROM h_AdminList ORDER BY role DESC, admin_name");
        Zones = await Db.Query("SELECT * FROM h_ZoneList ORDER BY zone_name");
    }

    public async Task<IActionResult> OnPostCreateAsync(string? firstName, string? middleName, string? lastName, string? username,
        string? password, string? password2, string? email, string? phone, DateOnly? dob, string? role, int? zoneId)
    {
        if (!RequireSuper()) return RedirectToPage();
        var v = new Validate()
            .Required(firstName, "First name").Required(lastName, "Last name")
            .Required(username, "Username").MaxLen(username, 30, "Username")
            .Required(password, "Password").That((password ?? "").Length >= 6, "The password needs at least 6 characters.")
            .Same(password, password2, "The two passwords don't match.")
            .Required(email, "Email").Email(email).Phone(phone).NotInFuture(dob, "Date of birth")
            .That(role is "Super Admin" or "Zone Admin", "Choose the role: Super Admin or Zone Admin.");
        if (role == "Zone Admin") v.Required(zoneId, "Zone (a Zone Admin needs a zone)");
        if (!v.Ok) { Fail(v.Error!); return RedirectToPage(); }

        var rc = await Db.Exec("Create_Admin", new
        {
            first_name = firstName, middle_name = middleName, last_name = lastName, username, password, email, phone, dob,
            role, zone_id = role == "Zone Admin" ? zoneId : null, super_admin_id = Uid
        });
        Report(rc, $"{firstName} {lastName} is now a {role}. They can log in as \"{username}\".", new()
        {
            [-1] = "Check the details: names, username, password and email are required, the phone needs 11 digits, and a Zone Admin needs a zone (a Super Admin has none).",
            [-2] = "This username or email is already used. Choose another one.",
            [-3] = "Only a Super Admin can create admins."
        });
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostAssignAsync(int? adminId, int? zoneId)
    {
        if (!RequireSuper()) return RedirectToPage();
        var v = new Validate().Required(adminId, "Zone Admin").Required(zoneId, "Zone");
        if (!v.Ok) { Fail(v.Error!); return RedirectToPage(); }
        var a = await Db.One("SELECT * FROM h_AdminList WHERE admin_id = @a", new { a = adminId });
        var z = await Db.One("SELECT * FROM h_ZoneList WHERE zone_id = @z", new { z = zoneId });
        var rc = await Db.Exec("Assign_Admin_Zone", new { admin_id = adminId, zone_id = zoneId, super_admin_id = Uid });
        Report(rc, $"{a?.S("admin_name")} now manages {z?.S("zone_name")}.", new()
        {
            [-1] = "Choose a Zone Admin and an existing zone. Super Admins don't have a zone.",
            [-3] = "Only a Super Admin can move admins between zones."
        });
        return RedirectToPage();
    }
}
