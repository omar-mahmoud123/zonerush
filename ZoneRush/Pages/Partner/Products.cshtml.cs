using Microsoft.AspNetCore.Mvc;
using ZoneRush.Data;
using ZoneRush.Infrastructure;

namespace ZoneRush.Pages.Partner;

/// <summary>
/// 3.4c manage my products (h_MyProducts): add or edit (Upsert_Product), deactivate/reactivate
/// (Toggle_Product_Status) and set or remove a discount (Set_Product_Promotion).
/// </summary>
public class ProductsModel : PartnerPage
{
    public List<Row> Products { get; set; } = [];
    [BindProperty(SupportsGet = true)] public string Show { get; set; } = "all";

    public async Task OnGetAsync()
    {
        await LoadBiz();
        Products = await Db.Query("SELECT * FROM dbo.h_MyProducts(@id) ORDER BY is_available DESC, category, product_name", new { id = Uid });
        if (Show == "on") Products = Products.Where(p => p.B("is_available")).ToList();
        if (Show == "off") Products = Products.Where(p => !p.B("is_available")).ToList();
    }

    public async Task<IActionResult> OnPostSaveAsync(int? productId, string? name, string? description, string? category, decimal? price, bool isAvailable)
    {
        await LoadBiz();
        if (Biz == null) { Fail("Register your business before adding products."); return RedirectToPage("/Partner/Business"); }
        Row? old = null;
        if (productId != null && (old = await MyProduct(productId.Value)) == null) { Fail("That product isn't yours. Pick one from your list."); return Back(); }
        var v = new Validate().Required(name, "Product name").MaxLen(name, 100, "Product name")
            .MaxLen(description, 255, "Description").Required(category, "Category").MaxLen(category, 50, "Category")
            .Positive(price, "Price");
        if (old != null) v.That(price >= old.D("discount_amount") * 2,
            $"The price can't go below {Fmt.Money(old.D("discount_amount") * 2)} while its discount is {Fmt.Money(old.D("discount_amount"))} (a discount is at most 50% of the price). Lower the discount first.");
        if (!v.Ok) { Fail(v.Error!); return Back(); }

        var rc = await Db.Exec("Upsert_Product", new
        {
            business_id = BizId, product_id = productId, name, description, category, price, is_available = isAvailable
        });
        Report(rc, productId == null ? $"{name} was added to your products." : $"{name} was updated.", new()
        {
            [-1] = "Check the product: name, category and a price above 0 are required, and the price must be at least double the current discount.",
            [-3] = "That product belongs to another business.",
            [-4] = "Your business is suspended, so you can't add or edit products until a Super Admin reinstates it."
        });
        return Back();
    }

    public async Task<IActionResult> OnPostToggleAsync(int productId, bool isAvailable)
    {
        await LoadBiz();
        var p = await MyProduct(productId);
        if (p == null) { Fail("That product isn't yours. Pick one from your list."); return Back(); }
        var rc = await Db.Exec("Toggle_Product_Status", new { product_id = productId, is_available = isAvailable });
        Report(rc, isAvailable ? $"{p.S("product_name")} is available again." : $"{p.S("product_name")} is hidden from customers.", new()
        {
            [-1] = "We couldn't find that product. Refresh the page.",
            [-4] = $"Your business is suspended, so {p.S("product_name")} can't be made available until a Super Admin reinstates it."
        });
        return Back();
    }

    public async Task<IActionResult> OnPostDiscountAsync(int productId, decimal? discount)
    {
        await LoadBiz();
        var p = await MyProduct(productId);
        if (p == null) { Fail("That product isn't yours. Pick one from your list."); return Back(); }
        var max = p.D("price") / 2;
        var v = new Validate().Range(discount, 0, max, $"The discount on {p.S("product_name")} (at most 50% of {Fmt.Money(p.D("price"))})");
        if (!v.Ok) { Fail(v.Error! + " Enter a smaller amount."); return Back(); }
        var rc = await Db.Exec("Set_Product_Promotion", new { product_id = productId, discount_amount = discount });
        Report(rc, discount == 0 ? $"The discount on {p.S("product_name")} was removed." : $"{p.S("product_name")} now sells for {Fmt.Money(p.D("price") - discount!.Value)} ({Fmt.Money(discount)} off).", new()
        {
            [-1] = $"The discount must be between 0 and 50% of the price ({Fmt.Money(max)}). Enter a smaller amount."
        });
        return Back();
    }
}
