using ZoneRush.Data;
using ZoneRush.Infrastructure;

namespace ZoneRush.Pages.Customer;

/// <summary>Customer home (3.5a): name, active address, wallet balance; quick links; recommendations (4.6.q).</summary>
public class IndexModel : CustomerPage
{
    public List<Row> Recommended { get; set; } = [];
    public List<Row> Categories { get; set; } = [];
    public List<Row> OnTheWay { get; set; } = [];
    public HashSet<int> FavProducts { get; set; } = [];
    public int CartItems { get; set; }
    public decimal CartTotal { get; set; }

    public async Task OnGetAsync()
    {
        await LoadProfile();
        Recommended = await Db.Query("SELECT * FROM dbo.Recommended_Products(@id)", new { id = Uid });
        Categories = await Db.Query("SELECT * FROM t58_ProductCategories ORDER BY product_count DESC, category");
        OnTheWay = await Db.Query("SELECT * FROM dbo.My_Order_History(@id) WHERE status IN ('Placed','In Progress') ORDER BY order_date DESC", new { id = Uid });
        FavProducts = (await Db.Query("SELECT product_id FROM dbo.My_Favorites(@id)", new { id = Uid })).Select(r => r.I("product_id")).ToHashSet();
        var cart = await ActiveCartId();
        if (cart != null)
        {
            var items = await Db.Query("SELECT * FROM dbo.h_CartItems(@c)", new { c = cart });
            CartItems = items.Sum(i => i.I("quantity"));
            CartTotal = items.Sum(i => i.D("line_total"));
        }
    }
}
