using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ZoneRush.Data;

namespace ZoneRush.Infrastructure;

/// <summary>Base class of every page: database access, the signed-in user and toast messages.</summary>
public abstract class AppPage : PageModel
{
    protected Db Db => HttpContext.RequestServices.GetRequiredService<Db>();

    /// <summary>The signed-in user's id, taken from the login cookie (never from a form).</summary>
    public int Uid => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
    public string UserRole => User.FindFirstValue(ClaimTypes.Role) ?? "";
    public bool IsSuper => User.FindFirstValue(Claims.AdminRole) == "Super Admin";

    // ---------- toasts (shown by _Toast after the redirect) ----------
    protected void Ok(string message) => TempData["toast_ok"] = message;
    protected void Fail(string message) => TempData["toast_err"] = message;

    /// <summary>Shows the success message for rc 0, else the page's message for that code.</summary>
    protected bool Report(int rc, string success, Dictionary<int, string>? errors = null)
    {
        if (rc == 0) { Ok(success); return true; }
        Fail(Msg.For(rc, errors));
        return false;
    }

    /// <summary>
    /// Post-Redirect-Get back to the page the form was on (keeps its filters), never to the
    /// ?handler=... URL of the POST itself.
    /// </summary>
    protected IActionResult Back()
    {
        var referer = Request.Headers.Referer.ToString();
        if (Uri.TryCreate(referer, UriKind.Absolute, out var u) && u.Host == Request.Host.Host
            && !u.Query.Contains("handler=", StringComparison.OrdinalIgnoreCase))
            return LocalRedirect(u.PathAndQuery + u.Fragment);
        return Redirect(Request.Path);
    }

    protected static string Json(object o) => JsonSerializer.Serialize(o);
}

public static class Claims
{
    public const string AdminRole = "zr_admin_role";
    public const string Zone = "zr_zone";
}

public static class Roles
{
    public const string Admin = "admin", Partner = "partner", Rider = "rider", Customer = "customer";

    public static string Title(string role) => role switch
    {
        Admin => "Admin", Partner => "Partner", Rider => "Rider", Customer => "Customer", _ => role
    };
}
