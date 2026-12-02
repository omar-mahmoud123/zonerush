using ZoneRush.Data;

namespace ZoneRush.Infrastructure;

/// <summary>Shared data for admin pages: my profile (h_AdminProfile) and default date ranges.</summary>
public abstract class AdminPage : AppPage
{
    public Row? Me { get; set; }
    public string? MyZone => Me?.Has("zone_name") == true ? Me.S("zone_name") : null;

    protected async Task LoadMe() => Me = await Db.One("SELECT * FROM dbo.h_AdminProfile(@id)", new { id = Uid });

    protected static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);
    protected static DateOnly YearStart => new(DateTime.Today.Year, 1, 1);

    /// <summary>Super Admin-only actions are refused here too, not only hidden (the database also checks).</summary>
    protected bool RequireSuper()
    {
        if (IsSuper) return true;
        Fail("Only a Super Admin can do this. Ask a Super Admin for help.");
        return false;
    }
}
