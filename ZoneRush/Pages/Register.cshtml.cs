using Microsoft.AspNetCore.Mvc;
using ZoneRush.Data;
using ZoneRush.Infrastructure;

namespace ZoneRush.Pages;

/// <summary>Registration: Customer_Register (4.3.a), Partner_Register (4.3.b), Rider_Register (4.3.c).</summary>
public class RegisterModel : AppPage
{
    [BindProperty(SupportsGet = true)] public string Role { get; set; } = Roles.Customer;
    [BindProperty] public AccountInput Input { get; set; } = new();
    public List<Row> Zones { get; set; } = [];

    public static readonly string[] All = [Roles.Customer, Roles.Partner, Roles.Rider];
    public static readonly string[] Vehicles = ["Motorcycle", "Scooter", "Bicycle", "Car"];

    public class AccountInput
    {
        public string? FirstName { get; set; }
        public string? MiddleName { get; set; }
        public string? LastName { get; set; }
        public string? Username { get; set; }
        public string? Password { get; set; }
        public string? Password2 { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public DateOnly? Dob { get; set; }
        public string? VehicleType { get; set; }
        public string? PlateNo { get; set; }
        public string? LicenseNo { get; set; }
        public int? ZoneId { get; set; }
    }

    public async Task OnGetAsync()
    {
        if (!All.Contains(Role)) Role = Roles.Customer;
        await Load();
    }

    private async Task Load() => Zones = await Db.Query("SELECT * FROM h_ZoneList ORDER BY zone_name");

    public async Task<IActionResult> OnPostAsync()
    {
        if (!All.Contains(Role)) Role = Roles.Customer;
        var i = Input;
        var v = new Validate()
            .Required(i.FirstName, "First name").MaxLen(i.FirstName, 30, "First name")
            .MaxLen(i.MiddleName, 30, "Middle name")
            .Required(i.LastName, "Last name").MaxLen(i.LastName, 30, "Last name")
            .Required(i.Username, "Username").MaxLen(i.Username, 30, "Username")
            .Required(i.Password, "Password").MaxLen(i.Password, 30, "Password")
            .That((i.Password ?? "").Length >= 6, "Your password needs at least 6 characters.")
            .Same(i.Password, i.Password2, "The two passwords don't match. Type the same password twice.")
            .Required(i.Email, "Email").Email(i.Email).MaxLen(i.Email, 100, "Email")
            .Phone(i.Phone)
            .NotInFuture(i.Dob, "Date of birth");
        if (Role == Roles.Rider)
            v.Required(i.VehicleType, "Vehicle type")
             .Required(i.PlateNo, "Plate number").MaxLen(i.PlateNo, 15, "Plate number")
             .Required(i.LicenseNo, "License number").MaxLen(i.LicenseNo, 20, "License number")
             .Required(i.ZoneId, "Zone");
        if (!v.Ok) { Fail(v.Error!); await Load(); return Page(); }

        var common = new
        {
            first_name = i.FirstName, middle_name = i.MiddleName, last_name = i.LastName,
            username = i.Username, password = i.Password, email = i.Email, phone = i.Phone, dob = i.Dob
        };
        int rc = Role switch
        {
            Roles.Partner => await Db.Exec("Partner_Register", common),
            Roles.Rider => await Db.Exec("Rider_Register", new
            {
                common.first_name, common.middle_name, common.last_name, common.username, common.password,
                common.email, common.phone, common.dob,
                vehicle_type = i.VehicleType, plate_no = i.PlateNo, license_no = i.LicenseNo, zone_id = i.ZoneId
            }),
            _ => await Db.Exec("Customer_Register", common)
        };

        var ok = Report(rc, $"Your {Roles.Title(Role).ToLower()} account \"{i.Username}\" is ready. Log in to get started.", new()
        {
            [-1] = "Some details are missing or not valid: names, username, password and email are required, the phone needs 11 digits and the birth date can't be in the future. Fix them and try again.",
            [-2] = Role == Roles.Rider
                ? "This username, email, plate number or license number is already registered. Use different ones, or log in if this is your account."
                : "This username or email is already registered. Choose another one, or log in if this is your account."
        });
        if (!ok) { await Load(); return Page(); }
        return RedirectToPage("/Login", new { role = Role });
    }
}
