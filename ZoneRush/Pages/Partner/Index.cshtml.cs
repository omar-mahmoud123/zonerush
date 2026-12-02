using Microsoft.AspNetCore.Mvc;
using ZoneRush.Data;
using ZoneRush.Infrastructure;

namespace ZoneRush.Pages.Partner;

/// <summary>
/// Partner home (3.4b): where my business stands (h_MyBusiness, h_BusinessPhones) and
/// updating my hours, website and phones (Update_Business_Info 4.5.b).
/// </summary>
public class IndexModel : PartnerPage
{
    public List<string> Phones { get; set; } = [];
    public int ProductCount { get; set; }
    public int AvailableCount { get; set; }
    public Row? Feedback { get; set; }

    public async Task OnGetAsync()
    {
        await LoadBiz();
        if (Biz == null) return;
        Phones = (await Db.Query("SELECT phone FROM dbo.h_BusinessPhones(@b)", new { b = BizId })).Select(r => r.S("phone")).ToList();
        var products = await Db.Query("SELECT * FROM dbo.h_MyProducts(@id)", new { id = Uid });
        ProductCount = products.Count;
        AvailableCount = products.Count(p => p.B("is_available"));
        Feedback = await Db.One("SELECT * FROM dbo.BusinessFeedbackOverview(@b)", new { b = BizId });
    }

    public async Task<IActionResult> OnPostInfoAsync(TimeOnly? opening, TimeOnly? closing, string? website, string? phone)
    {
        await LoadBiz();
        if (Biz == null) { Fail("Register your business first."); return RedirectToPage("/Partner/Business"); }
        var v = new Validate().Phone(phone, "New phone number").MaxLen(website, 255, "Website")
            .That(opening.HasValue == closing.HasValue, "Set both the opening and the closing hour, or leave both as they are.");
        if (!v.Ok) { Fail(v.Error!); return RedirectToPage(); }

        var rc = await Db.Exec("Update_Business_Info", new
        {
            business_id = BizId, opening_hour = opening, closing_hour = closing, phone, link_website = website
        });
        Report(rc, "Your business details are updated." + (string.IsNullOrWhiteSpace(phone) ? "" : $" {phone} was added to your phones."), new()
        {
            [-1] = "The phone number must be exactly 11 digits. Fix it and try again.",
            [-2] = $"{phone} is already one of your business phones."
        });
        return RedirectToPage();
    }
}
