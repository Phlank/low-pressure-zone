namespace LowPressureZone.Runescape;

public record RuneScapeMessage(string Text, RunescapeMessageColor Color, RunescapeMessageMotion Motion)
{
    public const int MaxLength = 160;

    private static readonly HashSet<string> Colors = new(StringComparer.OrdinalIgnoreCase)
    {
        "yellow", "red", "green", "cyan", "purple", "white",
        "flash1", "flash2", "flash3", "glow1", "glow2", "glow3"
    };

    private static readonly HashSet<string> Motions = new(StringComparer.OrdinalIgnoreCase)
    {
        "wave", "wave2", "shake", "scroll", "slide"
    };

    public static bool TryParse(string? input, out RuneScapeMessage? message)
    {
        message = null;
        if (string.IsNullOrWhiteSpace(input) || input.Length > MaxLength)
            return false;

        var color = "yellow";
        var motion = "none";
        var text = input;
        while (true)
        {
            var separator = text.IndexOf(':');
            if (separator < 0)
                break;

            var prefix = text[..separator];
            if (Colors.Contains(prefix))
                color = prefix.ToLowerInvariant();
            else if (Motions.Contains(prefix))
                motion = prefix.ToLowerInvariant();
            else
                break;

            text = text[(separator + 1)..];
        }

        if (string.IsNullOrWhiteSpace(text))
            return false;

        message = new RuneScapeMessage(text,
                                       Enum.Parse<RunescapeMessageColor>(color, true),
                                       Enum.Parse<RunescapeMessageMotion>(motion, true));
        return true;
    }
}