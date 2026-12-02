using System.Globalization;

namespace ZoneRush.Infrastructure;

/// <summary>Small display helpers used by the views.</summary>
public static class Fmt
{
    private static readonly CultureInfo En = CultureInfo.GetCultureInfo("en-US");

    public static string Money(decimal v) => "EGP " + v.ToString("#,##0.00", En);
    public static string Money(decimal? v) => v.HasValue ? Money(v.Value) : "—";
    public static string Num(decimal? v) => v.HasValue ? v.Value.ToString("#,##0.##", En) : "—";
    public static string Date(DateTime? d) => d?.ToString("d MMM yyyy", En) ?? "—";
    public static string DateTime(DateTime? d) => d?.ToString("d MMM yyyy, h:mm tt", En) ?? "—";
    public static string Clock(DateTime? d) => d?.ToString("h:mm tt", En) ?? "—";
    public static string Iso(DateOnly d) => d.ToString("yyyy-MM-dd", En);
    public static string Iso(DateTime? d) => d?.ToString("yyyy-MM-dd", En) ?? "";

    public static string Hour(TimeSpan? t) =>
        t.HasValue ? System.DateTime.Today.Add(t.Value).ToString("h:mm tt", En) : "—";

    public static string HoursRange(TimeSpan? open, TimeSpan? close) =>
        open.HasValue && close.HasValue && open == close ? "Open 24 hours" : $"{Hour(open)} – {Hour(close)}";

    public static string Minutes(decimal? m) => m.HasValue ? $"{m.Value:0.#} min" : "—";

    public static string Rating(decimal? r) => r.HasValue ? r.Value.ToString("0.0", En) : "New";

    public static string Initials(string name)
    {
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return string.Concat(parts.Take(2).Select(p => char.ToUpperInvariant(p[0])));
    }

    /// <summary>CSS modifier for a status pill.</summary>
    public static string StatusClass(string status) => status switch
    {
        "Active" or "Delivered" or "Used" => "ok",
        "Pending" or "Placed" or "Assigned" or "Unused" => "warn",
        "Picked Up" or "In Progress" => "info",
        "Suspended" or "Rejected" or "Cancelled" or "Blacklisted" => "bad",
        _ => "muted"
    };
}
