using System.Text.RegularExpressions;

namespace ZoneRush.Infrastructure;

/// <summary>
/// Checks form input before the database is called (spec 3.1e). Add rules in a chain;
/// <see cref="Error"/> is the first problem found, phrased so the user knows how to fix it.
/// </summary>
public class Validate
{
    public string? Error { get; private set; }
    public bool Ok => Error == null;

    private Validate Check(bool good, string message)
    {
        if (Error == null && !good) Error = message;
        return this;
    }

    public Validate Required(string? v, string field) =>
        Check(!string.IsNullOrWhiteSpace(v), $"{field} is required. Fill it in and try again.");

    public Validate Required<T>(T? v, string field) where T : struct =>
        Check(v.HasValue, $"{field} is required. Fill it in and try again.");

    public Validate MaxLen(string? v, int max, string field) =>
        Check(v == null || v.Trim().Length <= max, $"{field} can be at most {max} characters. Shorten it.");

    public Validate Phone(string? v, string field = "Phone number", bool required = false) =>
        string.IsNullOrWhiteSpace(v)
            ? Check(!required, $"{field} is required. Enter 11 digits, e.g. 01012345678.")
            : Check(Regex.IsMatch(v.Trim(), @"^\d{11}$"), $"{field} must be exactly 11 digits, e.g. 01012345678.");

    public Validate Card(string? v) =>
        Check(v != null && Regex.IsMatch(v.Replace(" ", ""), @"^\d{16}$"),
            "The card number must be exactly 16 digits. Check the number on your card.");

    public Validate Email(string? v) =>
        Check(v != null && Regex.IsMatch(v.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$"),
            "Enter a valid email address, e.g. name@mail.com.");

    public Validate Range(decimal? v, decimal min, decimal max, string field) =>
        Check(v.HasValue && v >= min && v <= max, $"{field} must be between {min:0.##} and {max:0.##}.");

    public Validate Range(int? v, int min, int max, string field) =>
        Check(v.HasValue && v >= min && v <= max, $"{field} must be between {min} and {max}.");

    public Validate Positive(decimal? v, string field) =>
        Check(v.HasValue && v > 0, $"{field} must be a number greater than 0.");

    public Validate NotNegative(decimal? v, string field) =>
        Check(v.HasValue && v >= 0, $"{field} must be 0 or more.");

    public Validate NotInFuture(DateOnly? d, string field) =>
        Check(d == null || d <= DateOnly.FromDateTime(DateTime.Today), $"{field} can't be in the future.");

    public Validate NotInPast(DateOnly? d, string field) =>
        Check(d.HasValue && d >= DateOnly.FromDateTime(DateTime.Today), $"{field} must be today or later.");

    public Validate DateOrder(DateOnly? from, DateOnly? to) =>
        Check(from.HasValue && to.HasValue && from <= to, "The start date must be on or before the end date.");

    public Validate Same(string? a, string? b, string message) => Check(a == b, message);

    public Validate That(bool condition, string message) => Check(condition, message);
}
