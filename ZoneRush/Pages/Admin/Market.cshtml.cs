using ZoneRush.Data;
using ZoneRush.Infrastructure;

namespace ZoneRush.Pages.Admin;

/// <summary>3.3f What sells most (TopSellingProducts), and which businesses do customers love or avoid (BusinessRatingsSummary)?</summary>
public class MarketModel : AdminPage
{
    public List<Row> Top { get; set; } = [];
    public List<Row> Loved { get; set; } = [];
    public List<Row> Avoided { get; set; } = [];
    public List<Row> Unrated { get; set; } = [];

    public async Task OnGetAsync()
    {
        Top = await Db.Query("SELECT * FROM TopSellingProducts ORDER BY units_sold DESC, product_id");
        var ratings = await Db.Query("SELECT * FROM BusinessRatingsSummary");
        var rated = ratings.Where(r => r.I("ratings_count") > 0).ToList();
        Loved = rated.Where(r => r.D("avg_rating") >= 4).OrderByDescending(r => r.D("avg_rating")).ThenByDescending(r => r.I("ratings_count")).ToList();
        Avoided = rated.Where(r => r.D("avg_rating") < 4).OrderBy(r => r.D("avg_rating")).ThenByDescending(r => r.I("ratings_count")).ToList();
        Unrated = ratings.Where(r => r.I("ratings_count") == 0).ToList();
    }
}
