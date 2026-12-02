using Microsoft.AspNetCore.Mvc;
using ZoneRush.Data;
using ZoneRush.Infrastructure;

namespace ZoneRush.Pages.Admin;

/// <summary>3.2e issue a voucher to a customer (Issue_Voucher, h_CustomerList) and view all active vouchers (ActiveVouchers).</summary>
public class VouchersModel : AdminPage
{
    public List<Row> Customers { get; set; } = [];
    public List<Row> Active { get; set; } = [];
    public Dictionary<int, Row> ById { get; set; } = [];

    public async Task OnGetAsync()
    {
        Customers = await Db.Query("SELECT * FROM h_CustomerList ORDER BY customer_name");
        ById = Customers.ToDictionary(c => c.I("customer_id"));
        Active = await Db.Query("SELECT * FROM ActiveVouchers ORDER BY expiry_date, promo_code");
    }

    public async Task<IActionResult> OnPostAsync(int? customerId, string? promoCode, string? kind, decimal? amount, DateOnly? expiry)
    {
        var pct = kind == "percent";
        var v = new Validate().Required(customerId, "Customer")
            .Required(promoCode, "Promo code").MaxLen(promoCode, 30, "Promo code")
            .That(kind is "percent" or "fixed", "Choose whether the voucher is a percentage or a fixed amount.")
            .Positive(amount, "Amount")
            .NotInPast(expiry, "The expiry date");
        if (pct) v.Range(amount, 1, 100, "A percentage voucher");
        if (!v.Ok) { Fail(v.Error!); return RedirectToPage(); }

        var c = await Db.One("SELECT * FROM h_CustomerList WHERE customer_id = @c", new { c = customerId });
        var code = promoCode!.Trim().ToUpperInvariant();
        var rc = await Db.Exec("Issue_Voucher", new
        {
            customer_id = customerId, promo_code = code, is_percentage = pct, amount, expiry_date = expiry, admin_id = Uid
        });
        Report(rc, $"The voucher {code} ({(pct ? $"{amount:0.##}% off" : $"{Fmt.Money(amount)} off")}) was issued to {c?.S("customer_name")}.", new()
        {
            [-1] = "Check the voucher: the amount must be more than 0 (a percentage from 1 to 100) and the expiry date today or later.",
            [-2] = $"The promo code {code} already exists. Choose another code.",
            [-3] = $"{c?.S("customer_name")} is blacklisted, so they can't receive vouchers. Lift the blacklist first."
        });
        return RedirectToPage();
    }
}
