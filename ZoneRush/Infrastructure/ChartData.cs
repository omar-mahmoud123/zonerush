using System.Text.Json;

namespace ZoneRush.Infrastructure;

/// <summary>Builds the JSON read by site.js to draw a Chart.js chart: &lt;canvas data-chart="..."&gt;.</summary>
public static class ChartData
{
    public record Series(string label, IEnumerable<decimal> data, string? backgroundColor = null, string? type = null, string? yAxisID = null);

    public static string Json(string type, IEnumerable<string> labels, IEnumerable<Series> datasets, bool horizontal = false, bool stacked = false) =>
        JsonSerializer.Serialize(new { type, labels, datasets, horizontal, stacked },
            new JsonSerializerOptions { DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull });
}
