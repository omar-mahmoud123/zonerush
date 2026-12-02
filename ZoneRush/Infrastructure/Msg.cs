namespace ZoneRush.Infrastructure;

/// <summary>
/// Turns a Milestone 2 return code (Table 3.1) into a message in the user's words that says
/// what went wrong and how to fix it. Pages pass specific messages for the codes a procedure
/// can return; any other code falls back to the general message of Table 3.1.
/// </summary>
public static class Msg
{
    public static string Generic(int rc) => rc switch
    {
        0 => "Done.",
        -1 => "Some of the information is missing or not valid. Check the highlighted fields and try again.",
        -2 => "This already exists. Choose a different value and try again.",
        -3 => "You are not allowed to do this. If you think this is a mistake, contact ZoneRush support.",
        -4 => "This can't be done in the record's current state. Refresh the page to see its latest status.",
        -5 => "This doesn't match your active address zone. Change your active address or choose another business.",
        -6 => "That is over the limit. You can order at most 10 of one product. Lower the quantity.",
        -7 => "The payment can't be made with this method. Choose another payment method.",
        -8 => "No rider is available in your zone right now. Try again in a few minutes.",
        -9 => "There is nothing to process. Add items first and try again.",
        _ => "Something went wrong. Please try again."
    };

    /// <summary>Picks the page's specific message for <paramref name="rc"/>, else the general one.</summary>
    public static string For(int rc, Dictionary<int, string>? specific) =>
        specific != null && specific.TryGetValue(rc, out var m) ? m : Generic(rc);

    public const string WrongLogin = "Wrong username or password. Check both and try again.";

    public const string DbError =
        "We couldn't save that because some values were not accepted. Check what you entered (lengths, numbers and dates) and try again.";
}
