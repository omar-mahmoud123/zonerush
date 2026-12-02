using Microsoft.AspNetCore.Mvc;
using ZoneRush.Data;
using ZoneRush.Infrastructure;

namespace ZoneRush.Pages.Customer;

/// <summary>
/// 3.6a business page: details, open now, rating (h_BusinessDetails, BusinessRatingsSummary) and
/// available products (h_BusinessProducts); add to cart with a quantity and note (3.5d).
/// </summary>
public class BusinessModel : CustomerPage
{
    [BindProperty(SupportsGet = true)] public int Id { get; set; }

    public Row? B { get; set; }
    public Row? Rating { get; set; }
    public List<Row> Products { get; set; } = [];
    public List<string> Phones { get; set; } = [];
    public HashSet<int> FavProducts { get; set; } = [];
    public bool IsFavorite { get; set; }
    public string? Type { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        B = await Db.One("SELECT * FROM dbo.h_BusinessDetails(@b)", new { b = Id });
        if (B == null) { Fail("We couldn't find that business. Pick one from the list."); return RedirectToPage("/Customer/Browse"); }
        await LoadProfile();
        Rating = await Db.One("SELECT * FROM BusinessRatingsSummary WHERE business_id = @b", new { b = Id });
        Type = Convert.ToString(await Db.Scalar("SELECT business_type FROM allBusinessProfiles WHERE business_id = @b", new { b = Id }));
        Products = await Db.Query("SELECT * FROM dbo.h_BusinessProducts(@b) ORDER BY category, product_name", new { b = Id });
        Phones = (await Db.Query("SELECT phone FROM dbo.h_BusinessPhones(@b)", new { b = Id })).Select(r => r.S("phone")).ToList();
        FavProducts = (await Db.Query("SELECT product_id FROM dbo.My_Favorites(@id)", new { id = Uid })).Select(r => r.I("product_id")).ToHashSet();
        IsFavorite = (await Db.One("SELECT 1 AS x FROM dbo.t58_MyFavoriteBusinesses(@id) WHERE business_id = @b", new { id = Uid, b = Id })) != null;
        return Page();
    }
}
