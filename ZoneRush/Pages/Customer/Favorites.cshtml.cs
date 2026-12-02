using ZoneRush.Data;
using ZoneRush.Infrastructure;

namespace ZoneRush.Pages.Customer;

/// <summary>3.6b favorites (My_Favorites, Toggle_Favorite) and products recommended for me (Recommended_Products).</summary>
public class FavoritesModel : CustomerPage
{
    public List<Row> Products { get; set; } = [];
    public List<Row> Businesses { get; set; } = [];
    public List<Row> Recommended { get; set; } = [];

    public async Task OnGetAsync()
    {
        Products = await Db.Query("SELECT * FROM dbo.My_Favorites(@id) ORDER BY is_orderable DESC, product_name", new { id = Uid });
        Businesses = await Db.Query("SELECT * FROM dbo.t58_MyFavoriteBusinesses(@id) ORDER BY business_name", new { id = Uid });
        Recommended = await Db.Query("SELECT * FROM dbo.Recommended_Products(@id)", new { id = Uid });
    }
}
