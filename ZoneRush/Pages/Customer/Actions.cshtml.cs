using Microsoft.AspNetCore.Mvc;
using ZoneRush.Infrastructure;

namespace ZoneRush.Pages.Customer;

/// <summary>
/// Buttons shown on many customer pages post here, then return to the page they came from:
/// add to cart (Create_Cart 4.6.e + Add_To_Cart 4.6.f) and favorites (Toggle_Favorite 4.6.o).
/// </summary>
public class ActionsModel : CustomerPage
{
    [BindProperty] public string? ReturnUrl { get; set; }

    private IActionResult Return() =>
        Url.IsLocalUrl(ReturnUrl) ? LocalRedirect(ReturnUrl!) : RedirectToPage("/Customer/Index");

    public IActionResult OnGet() => RedirectToPage("/Customer/Index");

    public async Task<IActionResult> OnPostAddAsync(int productId, int? quantity, string? notes, string? productName)
    {
        var v = new Validate().Range(quantity, 1, 10, "Quantity").MaxLen(notes, 255, "Note");
        if (!v.Ok) { Fail(v.Error!); return Return(); }

        var cartId = await ActiveCartId();
        var created = false;
        if (cartId == null)
        {
            // No Active cart for my active address yet: create one first.
            var rc = await Db.Exec("Create_Cart", new { customer_id = Uid });
            if (rc != 0)
            {
                Fail(Msg.For(rc, new()
                {
                    [-1] = "You don't have an active address yet, so we can't start a cart. Add an address under Addresses, then try again.",
                    [-3] = "Your account is blacklisted, so you can't start a cart. Contact ZoneRush support.",
                    [-2] = "You already have an open cart for this address. Open Cart & checkout to continue it."
                }));
                return Return();
            }
            cartId = await ActiveCartId();
            created = true;
        }

        var name = string.IsNullOrWhiteSpace(productName) ? "The product" : productName;
        var rc2 = await Db.Exec("Add_To_Cart", new { cart_id = cartId, product_id = productId, quantity, notes });
        Report(rc2, $"{quantity} × {name} added to your cart." + (created ? " We started a new cart for your active address." : ""), new()
        {
            [-1] = "That product or quantity is not valid. Choose a quantity from 1 to 10.",
            [-4] = $"{name} can't be added right now: it is unavailable, its business is not active, or your cart belongs to another address. Refresh the page or check your active address.",
            [-5] = $"{name} is sold by a business outside your active address's zone, so it can't be delivered to you. Change your active address or choose a business in your zone.",
            [-6] = $"You can order at most 10 of one product. Your cart would have more than 10 × {name}. Lower the quantity."
        });
        return Return();
    }

    public async Task<IActionResult> OnPostFavoriteAsync(int itemId, string itemType, string? itemName, bool isFavorite)
    {
        var rc = await Db.Exec("Toggle_Favorite", new { customer_id = Uid, item_id = itemId, item_type = itemType });
        var what = string.IsNullOrWhiteSpace(itemName) ? "It" : itemName;
        Report(rc, isFavorite ? $"{what} was removed from your favorites." : $"{what} was added to your favorites.", new()
        {
            [-1] = "We couldn't find that item any more. Refresh the page and try again."
        });
        return Return();
    }
}
