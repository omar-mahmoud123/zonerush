using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using ZoneRush.Infrastructure;

namespace ZoneRush.Pages;

/// <summary>
/// Log in for the four user types: CustomerLoginValidation, PartnerLoginValidation,
/// RiderLoginValidation, AdminLoginValidation (4.3.d–g), then h_GetUserId.
/// </summary>
public class LoginModel : AppPage
{
    [BindProperty(SupportsGet = true)] public string Role { get; set; } = Roles.Customer;
    [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }
    [BindProperty] public string? Username { get; set; }
    [BindProperty] public string? Password { get; set; }

    public string? Notice { get; set; }

    public static readonly string[] All = [Roles.Customer, Roles.Partner, Roles.Rider, Roles.Admin];

    public void OnGet()
    {
        // Sent here because a page needs another user type (spec 3.1c).
        if (!string.IsNullOrEmpty(ReturnUrl))
        {
            var needed = All.FirstOrDefault(r => ReturnUrl.StartsWith("/" + Roles.Title(r), StringComparison.OrdinalIgnoreCase));
            if (needed != null)
            {
                Role = needed;
                Notice = User.Identity?.IsAuthenticated == true
                    ? $"That page is only for {Roles.Title(needed)}s, and you are signed in as {Article(UserRole)} {Roles.Title(UserRole)}. Log in with {Article(needed)} {Roles.Title(needed).ToLower()} account to open it."
                    : $"Please log in as a {Roles.Title(needed).ToLower()} to open that page.";
            }
        }
        if (!All.Contains(Role)) Role = Roles.Customer;
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!All.Contains(Role)) Role = Roles.Customer;
        var v = new Validate().Required(Username, "Username").Required(Password, "Password");
        if (!v.Ok) { Fail(v.Error!); return Page(); }

        var fn = Role switch
        {
            Roles.Admin => "AdminLoginValidation",
            Roles.Partner => "PartnerLoginValidation",
            Roles.Rider => "RiderLoginValidation",
            _ => "CustomerLoginValidation"
        };
        var ok = Convert.ToBoolean(await Db.Scalar($"SELECT dbo.{fn}(@u, @p)", new { u = Username, p = Password }));
        if (!ok)
        {
            Fail(Msg.WrongLogin + (Role == Roles.Admin ? "" : $" Make sure you chose the right account type ({Roles.Title(Role)})."));
            return Page();
        }

        var id = Convert.ToInt32(await Db.Scalar("SELECT dbo.h_GetUserId(@u)", new { u = Username }));
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, id.ToString()),
            new(ClaimTypes.Role, Role),
        };
        string name;
        switch (Role)
        {
            case Roles.Admin:
                var a = await Db.One("SELECT * FROM dbo.h_AdminProfile(@id)", new { id });
                name = a?.S("admin_name") ?? Username!;
                claims.Add(new Claim(Claims.AdminRole, a?.S("role") ?? ""));
                if (a?.Has("zone_name") == true) claims.Add(new Claim(Claims.Zone, a.S("zone_name")));
                break;
            case Roles.Customer:
                var c = await Db.One("SELECT * FROM dbo.h_CustomerProfile(@id)", new { id });
                name = c?.S("customer_name") ?? Username!;
                break;
            default:
                name = Convert.ToString(await Db.Scalar("SELECT dbo.t58_UserName(@id)", new { id })) ?? Username!;
                break;
        }
        claims.Add(new Claim(ClaimTypes.Name, name));

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));

        Ok($"Welcome back, {name.Split(' ')[0]}!");
        var home = "/" + Roles.Title(Role);
        if (!string.IsNullOrEmpty(ReturnUrl) && Url.IsLocalUrl(ReturnUrl) && ReturnUrl.StartsWith(home, StringComparison.OrdinalIgnoreCase))
            return LocalRedirect(ReturnUrl);
        return RedirectToPage(home + "/Index");
    }

    private static string Article(string role) => role == Roles.Admin ? "an" : "a";
}
