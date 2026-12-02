using Microsoft.AspNetCore.Html;

namespace ZoneRush.Infrastructure;

/// <summary>Inline SVG line icons (24x24, stroke = currentColor).</summary>
public static class Icons
{
    private static readonly Dictionary<string, string> Paths = new()
    {
        ["home"] = "<path d='M3 10.5 12 3l9 7.5'/><path d='M5 9.5V21h14V9.5'/><path d='M10 21v-6h4v6'/>",
        ["store"] = "<path d='M3 9 4.5 4h15L21 9'/><path d='M3 9h18v2a3 3 0 0 1-6 0 3 3 0 0 1-6 0 3 3 0 0 1-6 0z'/><path d='M5 13v8h14v-8'/><path d='M10 21v-5h4v5'/>",
        ["check"] = "<path d='m5 12 5 5 9-10'/>",
        ["check-circle"] = "<circle cx='12' cy='12' r='9'/><path d='m8 12 3 3 5-6'/>",
        ["x"] = "<path d='M6 6l12 12M18 6 6 18'/>",
        ["building"] = "<rect x='4' y='3' width='16' height='18' rx='2'/><path d='M9 7h1M14 7h1M9 11h1M14 11h1M9 15h1M14 15h1'/>",
        ["shield"] = "<path d='M12 3 4 6v6c0 5 3.5 8 8 9 4.5-1 8-4 8-9V6z'/><path d='m9 12 2 2 4-4'/>",
        ["users"] = "<circle cx='9' cy='8' r='3.5'/><path d='M2.5 20a6.5 6.5 0 0 1 13 0'/><path d='M16 4.5a3.5 3.5 0 0 1 0 7M18 14a6 6 0 0 1 3.5 6'/>",
        ["user"] = "<circle cx='12' cy='8' r='4'/><path d='M4 21a8 8 0 0 1 16 0'/>",
        ["ticket"] = "<path d='M3 8a2 2 0 0 0 2-2h14a2 2 0 0 0 2 2v2a2 2 0 0 0 0 4v2a2 2 0 0 0-2 2H5a2 2 0 0 0-2-2v-2a2 2 0 0 0 0-4z'/><path d='M14 6v12' stroke-dasharray='2 2'/>",
        ["ban"] = "<circle cx='12' cy='12' r='9'/><path d='m5.6 5.6 12.8 12.8'/>",
        ["map"] = "<path d='m9 4-6 2.5v13.5l6-2.5 6 2.5 6-2.5V4l-6 2.5z'/><path d='M9 4v13.5M15 6.5V20'/>",
        ["chart"] = "<path d='M4 20V10M10 20V4M16 20v-7M22 20H2'/>",
        ["coins"] = "<ellipse cx='9' cy='7' rx='6' ry='3'/><path d='M3 7v4c0 1.7 2.7 3 6 3s6-1.3 6-3V7'/><path d='M3 11v4c0 1.7 2.7 3 6 3 1.2 0 2.3-.2 3.2-.5'/><circle cx='17' cy='16' r='4.5'/>",
        ["bike"] = "<circle cx='5.5' cy='17' r='3.5'/><circle cx='18.5' cy='17' r='3.5'/><path d='M15 6h2l3 11M5.5 17 9 9h7l-4.5 8H5.5M9 9 8 6H6'/>",
        ["trophy"] = "<path d='M8 21h8M12 17v4M7 4h10v5a5 5 0 0 1-10 0z'/><path d='M17 5h3v2a3 3 0 0 1-3 3M7 5H4v2a3 3 0 0 0 3 3'/>",
        ["cart"] = "<circle cx='9' cy='20' r='1.5'/><circle cx='18' cy='20' r='1.5'/><path d='M2 3h3l2.7 12.2a2 2 0 0 0 2 1.6h7.7a2 2 0 0 0 2-1.5L21 8H6'/>",
        ["search"] = "<circle cx='11' cy='11' r='7'/><path d='m20 20-3.5-3.5'/>",
        ["heart"] = "<path d='M12 20s-7.5-4.6-9.3-9.3C1.4 7.2 3.7 4 7 4c2 0 3.6 1.1 5 3 1.4-1.9 3-3 5-3 3.3 0 5.6 3.2 4.3 6.7C19.5 15.4 12 20 12 20z'/>",
        ["package"] = "<path d='m12 3 8.5 4.5v9L12 21l-8.5-4.5v-9z'/><path d='M12 12 3.5 7.5M12 12l8.5-4.5M12 12v9M7.8 5.3l8.4 4.5'/>",
        ["pin"] = "<path d='M12 21s-7-6.2-7-11.5a7 7 0 0 1 14 0C19 14.8 12 21 12 21z'/><circle cx='12' cy='9.5' r='2.5'/>",
        ["card"] = "<rect x='2.5' y='5' width='19' height='14' rx='2.5'/><path d='M2.5 10h19M6 15h4'/>",
        ["logout"] = "<path d='M15 4h3a2 2 0 0 1 2 2v12a2 2 0 0 1-2 2h-3'/><path d='M10 17l-5-5 5-5M5 12h11'/>",
        ["star"] = "<path d='m12 3 2.8 5.7 6.2.9-4.5 4.4 1 6.2L12 17.3 6.5 20.2l1-6.2L3 9.6l6.2-.9z'/>",
        ["clock"] = "<circle cx='12' cy='12' r='9'/><path d='M12 7v5l3 2'/>",
        ["plus"] = "<path d='M12 5v14M5 12h14'/>",
        ["edit"] = "<path d='M4 20h4L19 9l-4-4L4 16z'/><path d='m13.5 6.5 4 4'/>",
        ["trash"] = "<path d='M4 7h16M10 11v6M14 11v6M6 7l1 13h10l1-13M9 7V4h6v3'/>",
        ["truck"] = "<path d='M2 6h11v10H2zM13 10h4l4 4v2h-8'/><circle cx='6.5' cy='17.5' r='2'/><circle cx='17' cy='17.5' r='2'/>",
        ["alert"] = "<path d='M12 3 2 20h20z'/><path d='M12 10v4M12 17h.01'/>",
        ["info"] = "<circle cx='12' cy='12' r='9'/><path d='M12 11v5M12 8h.01'/>",
        ["arrow-left"] = "<path d='M19 12H5M11 18l-6-6 6-6'/>",
        ["arrow-right"] = "<path d='M5 12h14M13 6l6 6-6 6'/>",
        ["chevron-down"] = "<path d='m6 9 6 6 6-6'/>",
        ["menu"] = "<path d='M4 6h16M4 12h16M4 18h16'/>",
        ["eye"] = "<path d='M2 12s3.5-7 10-7 10 7 10 7-3.5 7-10 7S2 12 2 12z'/><circle cx='12' cy='12' r='3'/>",
        ["wallet"] = "<path d='M19 7V5a2 2 0 0 0-2-2H5a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2v-3'/><path d='M3 7h16a2 2 0 0 1 2 2v3h-5a2 2 0 0 0 0 4h5'/>",
        ["refresh"] = "<path d='M20 11a8 8 0 0 0-14.6-4.5L3 9M4 13a8 8 0 0 0 14.6 4.5L21 15'/><path d='M3 4v5h5M21 20v-5h-5'/>",
        ["percent"] = "<path d='M19 5 5 19'/><circle cx='7' cy='7' r='2.5'/><circle cx='17' cy='17' r='2.5'/>",
        ["phone"] = "<path d='M5 3h4l2 5-2.5 1.5a11 11 0 0 0 6 6L16 13l5 2v4a2 2 0 0 1-2 2A17 17 0 0 1 3 5a2 2 0 0 1 2-2z'/>",
        ["globe"] = "<circle cx='12' cy='12' r='9'/><path d='M3 12h18M12 3a14 14 0 0 1 0 18M12 3a14 14 0 0 0 0 18'/>",
        ["pulse"] = "<path d='M3 12h4l3-8 4 16 3-8h4'/>",
        ["zap"] = "<path d='M13 2 4 14h7l-1 8 9-12h-7z'/>",
        ["message"] = "<path d='M21 12a8 8 0 0 1-11.6 7.1L4 20l1-4.6A8 8 0 1 1 21 12z'/>",
        ["calendar"] = "<rect x='3' y='5' width='18' height='16' rx='2'/><path d='M3 10h18M8 3v4M16 3v4'/>",
        ["toggle"] = "<rect x='2' y='7' width='20' height='10' rx='5'/><circle cx='16' cy='12' r='3'/>",
        ["sparkles"] = "<path d='M12 3l1.8 4.7L18.5 9.5 13.8 11.3 12 16l-1.8-4.7L5.5 9.5l4.7-1.8z'/><path d='M19 15l.8 2.2L22 18l-2.2.8L19 21l-.8-2.2L16 18l2.2-.8z'/>",
        ["pill"] = "<rect x='3' y='8' width='18' height='8' rx='4' transform='rotate(-45 12 12)'/><path d='m8.5 8.5 7 7'/>",
        ["utensils"] = "<path d='M5 3v8a2 2 0 0 0 2 2h0a2 2 0 0 0 2-2V3M7 3v18M17 21V3c-2 0-4 2-4 6v4h4'/>",
        ["lock"] = "<rect x='4' y='10' width='16' height='11' rx='2'/><path d='M8 10V7a4 4 0 0 1 8 0v3'/>",
        ["repeat"] = "<path d='M17 2l4 4-4 4'/><path d='M3 11v-1a4 4 0 0 1 4-4h14M7 22l-4-4 4-4'/><path d='M21 13v1a4 4 0 0 1-4 4H3'/>",
        ["receipt"] = "<path d='M5 3h14v18l-3-2-2 2-2-2-2 2-2-2-3 2z'/><path d='M9 8h6M9 12h6M9 16h3'/>",
        ["flag"] = "<path d='M5 21V4M5 4h11l-2 4 2 4H5'/>",
    };

    public static IHtmlContent Get(string name, string cls = "i") =>
        new HtmlString($"<svg class='{cls}' viewBox='0 0 24 24' aria-hidden='true'>{(Paths.TryGetValue(name, out var p) ? p : "")}</svg>");

    /// <summary>The ZoneRush mark: speed lines + location pin with a hole.</summary>
    public static IHtmlContent LogoMark() => new HtmlString(
        "<svg viewBox='0 0 56 40' aria-hidden='true'>" +
        "<g class='lines' stroke-width='3.6' stroke-linecap='round'><line x1='9' y1='13' x2='26' y2='13'/><line x1='3' y1='20.5' x2='17' y2='20.5'/><line x1='9' y1='28' x2='22' y2='28'/></g>" +
        "<path fill='#FDCC06' fill-rule='evenodd' d='M38 3c-7.7 0-14 6-14 13.4 0 8.7 11.4 19.4 13 20.9a1.5 1.5 0 0 0 2 0C40.6 35.8 52 25.1 52 16.4 52 9 45.7 3 38 3zm0 8.2a5 5 0 1 1 0 10 5 5 0 0 1 0-10z'/>" +
        "</svg>");

    public static IHtmlContent Logo() => new HtmlString(
        $"{LogoMark()}<span class='wordmark'><span class='z'>Zone</span><span class='r'>Rush</span></span>");

    /// <summary>Five stars for a rating (null = no ratings yet).</summary>
    public static IHtmlContent Stars(decimal? rating)
    {
        if (!rating.HasValue) return new HtmlString("<span class='tag'>No ratings yet</span>");
        var full = (int)Math.Round(rating.Value);
        return new HtmlString("<span class='stars' title='" + rating.Value.ToString("0.0") + " out of 5'>" +
                              new string('★', full) + "<span class='off'>" + new string('★', 5 - full) + "</span></span>");
    }
}
