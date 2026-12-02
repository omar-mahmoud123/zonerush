using Microsoft.AspNetCore.Mvc;
using ZoneRush.Data;
using ZoneRush.Infrastructure;

namespace ZoneRush.Pages.Partner;

/// <summary>3.4b register my business, or register it again if it was Rejected (Register_Business 4.5.a).</summary>
public class BusinessModel : PartnerPage
{
    [BindProperty] public BizInput Input { get; set; } = new();
    public List<Row> Zones { get; set; } = [];
    public bool CanRegister => Biz == null || Biz.S("status") == "Rejected";

    public class BizInput
    {
        public string? Name { get; set; }
        public string? Description { get; set; }
        public string? Website { get; set; }
        public int? ZoneId { get; set; }
        public TimeOnly? Opening { get; set; }
        public TimeOnly? Closing { get; set; }
        public int? ExpectedMinutes { get; set; }
        public string? Phone { get; set; }
        public string? Type { get; set; } = "Restaurant";
        public string? Cuisine { get; set; }
        public string? FoodCategory { get; set; }
        public string? PharmacyType { get; set; }
    }

    public async Task OnGetAsync()
    {
        await Load();
        if (Biz != null)
        {
            Input = new BizInput
            {
                Name = Biz.S("business_name"), Description = Biz.S("description"), Website = Biz.S("link_website"),
                ZoneId = Biz.I("zone_id"), Opening = Biz.Time("opening_hour") is TimeSpan o ? TimeOnly.FromTimeSpan(o) : null,
                Closing = Biz.Time("closing_hour") is TimeSpan c ? TimeOnly.FromTimeSpan(c) : null,
                ExpectedMinutes = Biz.I("expected_delivery_time"), Type = Biz.S("business_type"),
                Cuisine = Biz.S("cuisine_type"), FoodCategory = Biz.S("food_category"), PharmacyType = Biz.S("pharmacy_type")
            };
        }
    }

    private async Task Load()
    {
        await LoadBiz();
        Zones = await Db.Query("SELECT * FROM h_ZoneList ORDER BY zone_name");
    }

    public async Task<IActionResult> OnPostAsync()
    {
        await Load();
        var i = Input;
        var v = new Validate()
            .Required(i.Name, "Business name").MaxLen(i.Name, 100, "Business name")
            .MaxLen(i.Description, 255, "Description").MaxLen(i.Website, 255, "Website")
            .Required(i.ZoneId, "Zone").Required(i.Opening, "Opening hour").Required(i.Closing, "Closing hour")
            .Range(i.ExpectedMinutes, 1, 600, "Expected delivery time (minutes)")
            .Phone(i.Phone, "Business phone")
            .That(i.Type is "Restaurant" or "Pharmacy", "Choose whether it is a restaurant or a pharmacy.");
        if (i.Type == "Restaurant") v.Required(i.Cuisine, "Cuisine type").Required(i.FoodCategory, "Food category");
        if (i.Type == "Pharmacy") v.Required(i.PharmacyType, "Pharmacy type");
        if (!v.Ok) { Fail(v.Error!); return Page(); }

        var again = Biz?.S("status") == "Rejected";
        var rc = await Db.Exec("Register_Business", new
        {
            partner_id = Uid, name = i.Name, description = i.Description, link_website = i.Website, zone_id = i.ZoneId,
            opening_hour = i.Opening, closing_hour = i.Closing, expected_delivery_time = i.ExpectedMinutes, phone = i.Phone,
            business_type = i.Type,
            cuisine_type = i.Type == "Restaurant" ? i.Cuisine : null, food_category = i.Type == "Restaurant" ? i.FoodCategory : null,
            pharmacy_type = i.Type == "Pharmacy" ? i.PharmacyType : null
        });
        if (Report(rc, again ? $"{i.Name} was sent for review again. It is Pending until an admin approves it."
                             : $"{i.Name} is registered! It is Pending until an admin of its zone approves it.", new()
            {
                [-1] = "Some details are missing or not valid: name, zone, hours, a delivery time above 0, an 11-digit phone, and the restaurant or pharmacy fields are required.",
                [-2] = $"You already have a business ({Biz?.S("business_name")}, {Biz?.S("status")}). You can register again only if it was rejected.",
                [-3] = "Only partner accounts can register a business."
            }))
            return RedirectToPage("/Partner/Index");
        return Page();
    }
}
