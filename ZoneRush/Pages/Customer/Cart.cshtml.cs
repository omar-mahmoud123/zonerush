using Microsoft.AspNetCore.Mvc;
using ZoneRush.Data;
using ZoneRush.Infrastructure;

namespace ZoneRush.Pages.Customer;

/// <summary>
/// 3.5d cart (Create_Cart, h_CartItems, Remove_From_Cart) and 3.5e checkout: the total is shown
/// per business with delivery fees and voucher discount (t58_CartBreakdown, Calculate_Voucher_Discount,
/// h_MyCards, h_MyVouchers) before Checkout_Cart is called.
/// </summary>
public class CartModel : CustomerPage
{
    [BindProperty(SupportsGet = true)] public string Method { get; set; } = "Cash";
    [BindProperty(SupportsGet = true)] public int? CardId { get; set; }
    [BindProperty(SupportsGet = true)] public int? VoucherId { get; set; }

    public int? CartId { get; set; }
    public List<Row> Items { get; set; } = [];
    public List<Row> Breakdown { get; set; } = [];
    public List<Row> Cards { get; set; } = [];
    public List<Row> Vouchers { get; set; } = [];
    public decimal Subtotal { get; set; }
    public decimal Fees { get; set; }
    public decimal Discount { get; set; }
    public decimal Total => Subtotal + Fees - Discount;
    public Row? Voucher => Vouchers.FirstOrDefault(v => v.I("voucher_id") == VoucherId);

    public static readonly string[] Methods = ["Cash", "Card", "Wallet"];

    public async Task OnGetAsync() => await Load();

    private async Task Load()
    {
        if (!Methods.Contains(Method)) Method = "Cash";
        await LoadProfile();
        CartId = await ActiveCartId();
        Cards = await Db.Query("SELECT * FROM dbo.h_MyCards(@id) ORDER BY expiration_date DESC", new { id = Uid });
        Vouchers = await Db.Query("SELECT * FROM dbo.h_MyVouchers(@id) ORDER BY expiry_date", new { id = Uid });
        if (VoucherId != null && Voucher == null) VoucherId = null;
        if (Method == "Card" && CardId == null && Cards.Count > 0) CardId = Cards[0].I("card_id");
        if (CartId == null) return;

        Items = await Db.Query("SELECT * FROM dbo.h_CartItems(@c) ORDER BY business_name, product_name", new { c = CartId });
        Breakdown = await Db.Query("SELECT * FROM dbo.t58_CartBreakdown(@c) ORDER BY business_id", new { c = CartId });
        Subtotal = Breakdown.Sum(r => r.D("items_subtotal"));
        Fees = Breakdown.Sum(r => r.D("delivery_fee"));
        if (VoucherId != null && Breakdown.Count > 0)
            Discount = Convert.ToDecimal(await Db.Scalar("SELECT dbo.Calculate_Voucher_Discount(@v, @s)", new { v = VoucherId, s = Subtotal }) ?? 0m);
        if (Discount < 0) Discount = 0;
    }

    public async Task<IActionResult> OnPostCreateAsync()
    {
        var rc = await Db.Exec("Create_Cart", new { customer_id = Uid });
        Report(rc, "Your new cart is ready. Browse businesses in your zone and add products.", new()
        {
            [-1] = "You don't have an active address, so we can't start a cart. Add an address first.",
            [-2] = "You already have an open cart for your active address. Keep using it below.",
            [-3] = "Your account is blacklisted, so you can't start a cart. Contact ZoneRush support."
        });
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRemoveAsync(int productId, string? productName)
    {
        var cart = await ActiveCartId();
        if (cart == null) { Fail("You don't have an open cart for your active address."); return RedirectToPage(); }
        var rc = await Db.Exec("Remove_From_Cart", new { cart_id = cart, product_id = productId });
        Report(rc, $"{productName ?? "The product"} was removed from your cart.", new()
        {
            [-1] = "That product is no longer in your cart. Refresh the page.",
            [-4] = "This cart can't be changed any more (it was checked out or belongs to another address)."
        });
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostCheckoutAsync()
    {
        await Load();
        if (CartId == null) { Fail("You don't have an open cart. Add products first."); return RedirectToPage(); }
        var v = new Validate().That(Methods.Contains(Method), "Choose how you want to pay: Cash, Card or Wallet.");
        if (Method == "Card") v.That(CardId != null && Cards.Any(c => c.I("card_id") == CardId), "Choose one of your saved cards, or add a card under Cards.");
        if (!v.Ok) { Fail(v.Error!); return RedirectToPage(new { Method, CardId, VoucherId }); }

        var rc = await Db.Exec("Checkout_Cart", new
        {
            cart_id = CartId, voucher_id = VoucherId, payment_method = Method, card_id = Method == "Card" ? CardId : null
        });
        if (rc == 0)
        {
            var order = await Db.One("SELECT TOP 1 * FROM dbo.My_Order_History(@id) ORDER BY order_id DESC", new { id = Uid });
            Ok($"Order #{order?.I("order_id")} is placed! You pay {Fmt.Money(order?.D("total_amount"))} by {Method}. Riders are being assigned now.");
            return Redirect(Url.Page("/Customer/Orders") + $"#order-{order?.I("order_id")}");
        }

        Fail(Msg.For(rc, new()
        {
            [-1] = VoucherId != null
                ? "The voucher can't be used: it has expired or no longer exists. Remove the voucher and try again."
                : "Something in your checkout is not valid. Choose a payment method and try again.",
            [-3] = Profile?.S("account_status") == "Blacklisted"
                ? "Your account is blacklisted, so you cannot check out. Contact ZoneRush support."
                : "That voucher belongs to another customer. Choose one of your own vouchers.",
            [-4] = ExplainBlocked(),
            [-5] = "Some products are from a business outside your active address's zone. Remove them or change your active address.",
            [-7] = Method == "Wallet"
                ? $"Your wallet balance ({Fmt.Money(Profile?.D("wallet_balance"))}) is less than the total ({Fmt.Money(Total)}). Choose Cash or Card."
                : "This card can't be charged: choose one of your cards that hasn't expired, or pay with Cash or Wallet.",
            [-8] = $"No rider is available in {Profile?.S("active_zone")} right now. Try again in a few minutes.",
            [-9] = "Your cart is empty. Add products before checking out."
        }));
        return RedirectToPage(new { Method, CardId, VoucherId });
    }

    /// <summary>Checkout_Cart returns -4 for several reasons; name the one that applies.</summary>
    private string ExplainBlocked()
    {
        var closed = Breakdown.Where(b => !b.B("is_open_now")).Select(b => $"{b.S("business_name")} (opens {Fmt.Hour(b.Time("opening_hour"))})").ToList();
        var inactive = Breakdown.Where(b => b.S("business_status") != "Active").Select(b => b.S("business_name")).ToList();
        var gone = Items.Where(i => !i.B("is_available")).Select(i => i.S("product_name")).ToList();
        if (inactive.Any()) return $"{string.Join(", ", inactive)} is not taking orders now. Remove its products from your cart and try again.";
        if (gone.Any()) return $"{string.Join(", ", gone)} is no longer available. Remove it from your cart and try again.";
        if (closed.Any()) return $"{string.Join(", ", closed)} is closed right now. Check out while it's open, or remove its products.";
        if (VoucherId != null) return "This voucher was already used. Choose another voucher or check out without one.";
        return "This cart can't be checked out any more. Refresh the page and make sure your active address is the one of this cart.";
    }
}
