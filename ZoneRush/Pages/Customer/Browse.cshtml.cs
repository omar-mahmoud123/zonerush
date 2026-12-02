using Microsoft.AspNetCore.Mvc;
using ZoneRush.Data;
using ZoneRush.Infrastructure;

namespace ZoneRush.Pages.Customer;

/// <summary>
/// 3.6a: search businesses by name (Search_Platform 4.8.a) or browse them by product category
/// (Nearby_Businesses_By_Category 4.8.c), with ratings (BusinessRatingsSummary 4.2.c).
/// </summary>
public class BrowseModel : CustomerPage
{
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public string? Category { get; set; }

    public List<Row> Results { get; set; } = [];
    public List<Row> Categories { get; set; } = [];
    public Dictionary<int, Row> Profiles { get; set; } = [];
    public Dictionary<int, Row> Ratings { get; set; } = [];
    public HashSet<int> FavBusinesses { get; set; } = [];
    public string Mode { get; set; } = "zone";

    public async Task OnGetAsync()
    {
        await LoadProfile();
        Categories = await Db.Query("SELECT * FROM t58_ProductCategories ORDER BY category");
        Profiles = (await Db.Query("SELECT * FROM allBusinessProfiles")).ToDictionary(r => r.I("business_id"));
        Ratings = (await Db.Query("SELECT * FROM BusinessRatingsSummary")).ToDictionary(r => r.I("business_id"));
        FavBusinesses = (await Db.Query("SELECT business_id FROM dbo.t58_MyFavoriteBusinesses(@id)", new { id = Uid }))
            .Select(r => r.I("business_id")).ToHashSet();

        if (!string.IsNullOrWhiteSpace(Q))
        {
            Mode = "search";
            Q = Q.Trim();
            if (Q.Length > 100) Q = Q[..100];
            Results = await Db.Query("SELECT * FROM dbo.Search_Platform(@id, @q) ORDER BY priority, business_id", new { id = Uid, q = Q });
        }
        else if (!string.IsNullOrWhiteSpace(Category) && Profile?.Has("active_address_id") == true)
        {
            Mode = "category";
            Results = await Db.Query(
                "SELECT * FROM dbo.Nearby_Businesses_By_Category(@a, @c) ORDER BY same_zone DESC, zone_avg_delivery_time, business_id",
                new { a = Profile.I("active_address_id"), c = Category });
        }
        else if (Profile?.Has("active_zone") == true)
        {
            // Default view: the active businesses of my active address's zone.
            Results = Profiles.Values
                .Where(b => b.S("status") == "Active" && b.S("zone_name") == Profile.S("active_zone"))
                .OrderBy(b => b.S("business_name")).ToList();
        }
    }
}
