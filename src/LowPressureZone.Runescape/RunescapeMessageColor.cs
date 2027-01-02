namespace LowPressureZone.Runescape;

public enum RunescapeMessageColor
{
    Yellow,
    Red,
    Green,
    Cyan,
    Purple,
    White,
    Flash1,
    Flash2,
    Flash3,
    Glow1,
    Glow2,
    Glow3
}

public static class RunescapeMessageColorExtensions
{
    public static bool IsFlash(this RunescapeMessageColor color) =>
        color is RunescapeMessageColor.Flash1 or RunescapeMessageColor.Flash2 or RunescapeMessageColor.Flash3;

    public static bool IsGlow(this RunescapeMessageColor color) =>
        color is RunescapeMessageColor.Glow1 or RunescapeMessageColor.Glow2 or RunescapeMessageColor.Glow3;
    
    public static int InterpolateValue(this RunescapeMessageColor color, double time)
    {
        var flash = time / 150 * 8 % 1 < 0.5;
        return color switch
        {
            RunescapeMessageColor.Yellow => 0xffff00,
            RunescapeMessageColor.Red => 0xff0000,
            RunescapeMessageColor.Green => 0x00ff00,
            RunescapeMessageColor.Cyan => 0x00ffff,
            RunescapeMessageColor.Purple => 0xff00ff,
            RunescapeMessageColor.White => 0xffffff,
            RunescapeMessageColor.Flash1 => flash ? 0xff0000 : 0xffff00,
            RunescapeMessageColor.Flash2 => flash ? 0x0000ff : 0x00ffff,
            RunescapeMessageColor.Flash3 => flash ? 0x00b000 : 0x80ff80,
            RunescapeMessageColor.Glow1 => Interpolate(new[] { 0xff0000, 0xffff00, 0x00ff00, 0x00ffff }, time),
            RunescapeMessageColor.Glow2 => Interpolate(new[] { 0xff0000, 0xff00ff, 0x0000ff }, time),
            RunescapeMessageColor.Glow3 => Interpolate(new[] { 0xffffff, 0x00ff00, 0xffffff, 0x00ffff }, time),
            _ => throw new ArgumentOutOfRangeException(nameof(color))
        };
    }

    private static int Interpolate(int[] colors, double time)
    {
        var position = time / 150 * colors.Length;
        var index = (int)position;
        var fraction = position - index;
        var start = colors[index];
        var end = colors[(index + 1) % colors.Length];
        var result = 0;
        foreach (var shift in new[] { 16, 8, 0 })
            result |= (int)Math.Round(((start >> shift) & 255) * (1 - fraction) + ((end >> shift) & 255) * fraction) <<
                      shift;
        return result;
    }
}