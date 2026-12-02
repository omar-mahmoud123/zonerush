using ZoneRush.Data;

namespace ZoneRush.Infrastructure;

/// <summary>Shared data for partner pages: my business (h_MyBusiness), if I registered one.</summary>
public abstract class PartnerPage : AppPage
{
    public Row? Biz { get; set; }
    public int? BizId => Biz?.I("business_id");

    protected async Task<Row?> LoadBiz() => Biz = await Db.One("SELECT * FROM dbo.h_MyBusiness(@id)", new { id = Uid });

    /// <summary>Spec 3.1d: a product id is used only if it belongs to my business (h_MyProducts).</summary>
    protected async Task<Row?> MyProduct(int productId) =>
        await Db.One("SELECT * FROM dbo.h_MyProducts(@id) WHERE product_id = @p", new { id = Uid, p = productId });
}
