using Microsoft.AspNetCore.Mvc;
using ZoneRush.Data;
using ZoneRush.Infrastructure;

namespace ZoneRush.Pages.Customer;

/// <summary>3.5c save a card (Add_Card); only the last 4 digits are ever shown (h_MyCards).</summary>
public class CardsModel : CustomerPage
{
    public List<Row> Cards { get; set; } = [];

    public async Task OnGetAsync() =>
        Cards = await Db.Query("SELECT * FROM dbo.h_MyCards(@id) ORDER BY expiration_date DESC", new { id = Uid });

    public async Task<IActionResult> OnPostAsync(string? cardNo, string? holder, string? expiry)
    {
        cardNo = cardNo?.Replace(" ", "");
        DateOnly? exp = null;
        // <input type=month> gives yyyy-MM; a card is valid until the last day of that month.
        if (DateOnly.TryParseExact((expiry ?? "") + "-01", "yyyy-MM-dd", out var first))
            exp = first.AddMonths(1).AddDays(-1);
        var v = new Validate().Card(cardNo).Required(holder, "Card holder name").MaxLen(holder, 100, "Card holder name")
            .Required(exp, "Expiry month").NotInPast(exp, "The expiry month");
        if (!v.Ok) { Fail(v.Error!); return RedirectToPage(); }

        var rc = await Db.Exec("Add_Card", new { customer_id = Uid, card_no = cardNo, card_holder_name = holder, expiration_date = exp });
        Report(rc, $"Card ending in {cardNo![^4..]} is saved.", new()
        {
            [-1] = "Check the card: the number needs 16 digits, the holder name is required and the card must not be expired.",
            [-2] = $"You already saved the card ending in {cardNo![^4..]}.",
            [-3] = "We couldn't find your customer account. Log out and log in again."
        });
        return RedirectToPage();
    }
}
