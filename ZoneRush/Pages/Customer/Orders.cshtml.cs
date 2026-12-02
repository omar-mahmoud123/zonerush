using Microsoft.AspNetCore.Mvc;
using ZoneRush.Data;
using ZoneRush.Infrastructure;

namespace ZoneRush.Pages.Customer;

/// <summary>
/// 3.6c my orders with progress and estimated arrival (My_Order_History, h_OrderSubOrders,
/// ZoneDeliveryPerformance); 3.6d cancel (Cancel_Order) and reorder (Reorder);
/// 3.6e feedback (Submit_Feedback) and rider rating (Rate_Rider).
/// </summary>
public class OrdersModel : CustomerPage
{
    public List<Row> Orders { get; set; } = [];
    public Dictionary<int, List<Row>> Parts { get; set; } = [];
    public Dictionary<int, Row> Refunds { get; set; } = [];
    public Dictionary<string, decimal?> ZoneAvg { get; set; } = [];
    public List<Row> Addresses { get; set; } = [];
    [BindProperty(SupportsGet = true)] public string Show { get; set; } = "all";

    public async Task OnGetAsync()
    {
        await LoadProfile();
        Orders = await Db.Query("SELECT * FROM dbo.My_Order_History(@id) ORDER BY order_date DESC, order_id DESC", new { id = Uid });
        if (Show == "active") Orders = Orders.Where(o => o.S("status") is "Placed" or "In Progress").ToList();
        foreach (var o in Orders)
        {
            var id = o.I("order_id");
            Parts[id] = await Db.Query("SELECT * FROM dbo.h_OrderSubOrders(@o) ORDER BY suborder_id", new { o = id });
            if (o.S("status") is "Placed" or "In Progress")
            {
                var r = await Db.One("SELECT * FROM dbo.t58_OrderRefundPreview(@o)", new { o = id });
                if (r != null) Refunds[id] = r;
            }
        }
        ZoneAvg = (await Db.Query("SELECT * FROM ZoneDeliveryPerformance"))
            .ToDictionary(z => z.S("zone_name"), z => z.DN("avg_tracking_time"));
        Addresses = await Db.Query("SELECT * FROM dbo.h_MyAddresses(@id) ORDER BY is_active DESC, address_id", new { id = Uid });
    }

    public async Task<IActionResult> OnPostCancelAsync(int orderId)
    {
        var o = await MyOrder(orderId);
        if (o == null) { Fail("That order isn't one of yours. Pick an order from your list."); return RedirectToPage(); }
        var refund = await Db.One("SELECT * FROM dbo.t58_OrderRefundPreview(@o)", new { o = orderId });
        var rc = await Db.Exec("Cancel_Order", new { order_id = orderId });
        var back = refund == null ? "" : refund.B("refund_to_wallet")
            ? $" {Fmt.Money(refund.D("refundable_amount"))} went back to your wallet."
            : " It was a cash order, so you pay nothing.";
        Report(rc, $"Order #{orderId} is cancelled.{back}", new()
        {
            [-1] = "We couldn't find that order. Refresh the page.",
            [-4] = o.S("status") == "Cancelled"
                ? $"Order #{orderId} is already cancelled."
                : $"Order #{orderId} cannot be cancelled because a part of it was already picked up or delivered."
        });
        return Redirect(Url.Page("/Customer/Orders") + $"#order-{orderId}");
    }

    public async Task<IActionResult> OnPostReorderAsync(int orderId, int? addressId)
    {
        var o = await MyOrder(orderId);
        if (o == null) { Fail("That order isn't one of yours. Pick an order from your list."); return RedirectToPage(); }
        if (addressId == null) { Fail("Choose the address to deliver the new order to."); return RedirectToPage(); }
        var a = await MyAddress(addressId.Value);
        if (a == null) { Fail("Choose one of your own addresses."); return RedirectToPage(); }

        var rc = await Db.Exec("Reorder", new { order_id = orderId, address_id = addressId });
        if (Report(rc, $"The products of order #{orderId} that are still available are in a new cart for {a.S("description")}. Review it and check out.", new()
            {
                [-1] = "We couldn't find that order. Refresh the page.",
                [-2] = $"{a.S("description")} already has an open cart. Check out or empty that cart first, or choose another address.",
                [-3] = Profile?.S("account_status") == "Blacklisted"
                    ? "Your account is blacklisted, so you cannot reorder. Contact ZoneRush support."
                    : "That address isn't yours. Choose one of your addresses.",
                [-5] = $"{a.S("description")} is in {a.S("zone_name")}, but order #{orderId} came from businesses in {o.S("zone_name")}. Choose an address in {o.S("zone_name")}.",
                [-9] = $"None of the products of order #{orderId} can be ordered right now (they are unavailable or their business is closed for orders)."
            }))
            return RedirectToPage("/Customer/Cart");
        return Redirect(Url.Page("/Customer/Orders") + $"#order-{orderId}");
    }

    public async Task<IActionResult> OnPostFeedbackAsync(int orderId, int subOrderId, string? headline, string? description, int? rating)
    {
        var s = await MySubOrder(orderId, subOrderId);
        if (s == null) { Fail("That order part isn't one of yours."); return RedirectToPage(); }
        var v = new Validate().Required(headline, "Headline").MaxLen(headline, 100, "Headline")
            .MaxLen(description, 500, "Your comment").Range(rating, 1, 5, "Rating (stars)");
        if (!v.Ok) { Fail(v.Error!); return Redirect(Url.Page("/Customer/Orders") + $"#order-{orderId}"); }

        var rc = await Db.Exec("Submit_Feedback", new { suborder_id = subOrderId, headline, description, rating });
        Report(rc, $"Thanks! Your {rating}-star review of {s.S("business_name")} is posted.", new()
        {
            [-1] = "Write a headline and pick 1 to 5 stars, then send again.",
            [-2] = $"You already reviewed this part of the order from {s.S("business_name")}. Each part can be reviewed once.",
            [-4] = $"You can review {s.S("business_name")} once this part is delivered."
        });
        return Redirect(Url.Page("/Customer/Orders") + $"#order-{orderId}");
    }

    public async Task<IActionResult> OnPostRateAsync(int orderId, int subOrderId, int? riderRating)
    {
        var s = await MySubOrder(orderId, subOrderId);
        if (s == null) { Fail("That order part isn't one of yours."); return RedirectToPage(); }
        var v = new Validate().Range(riderRating, 1, 5, "Rider rating (stars)");
        if (!v.Ok) { Fail(v.Error!); return Redirect(Url.Page("/Customer/Orders") + $"#order-{orderId}"); }

        var rc = await Db.Exec("Rate_Rider", new { suborder_id = subOrderId, rider_rating = riderRating });
        Report(rc, $"You rated {s.S("rider_name")} {riderRating} star(s). Thank you!", new()
        {
            [-1] = "Pick 1 to 5 stars for your rider.",
            [-2] = $"You already rated {s.S("rider_name")} for this delivery.",
            [-4] = "You can rate the rider once this part is delivered."
        });
        return Redirect(Url.Page("/Customer/Orders") + $"#order-{orderId}");
    }
}
