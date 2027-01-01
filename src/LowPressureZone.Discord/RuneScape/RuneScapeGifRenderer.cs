using System.Text;
using ImageMagick;
using SkiaSharp;

namespace LowPressureZone.Discord.RuneScape;

internal interface IRuneScapeGifRenderer
{
    byte[] Render(RuneScapeMessage message);
}

internal sealed class RuneScapeRenderException(string message) : Exception(message);

internal sealed class RuneScapeGifRenderer : IRuneScapeGifRenderer
{
    private const int Scale = 2;
    private const int Height = 36;
    private const int FrameCount = 75;
    private const int MaxWidth = 8192;
    private const int MaxFileSize = 8 * 1024 * 1024;
    private static readonly int[] Stone = [0x4a, 0x42, 0x34];

    public byte[] Render(RuneScapeMessage message)
    {
        using var fontStream = typeof(RuneScapeGifRenderer).Assembly
            .GetManifestResourceStream("LowPressureZone.Discord.Assets.DejaVuSans-Bold.ttf")
            ?? throw new InvalidOperationException("The RuneScape font is missing.");
        using var typeface = SKTypeface.FromStream(fontStream)
            ?? throw new InvalidOperationException("The RuneScape font could not be loaded.");
        using var font = new SKFont(typeface, 16);
        using var paint = new SKPaint { Color = SKColors.Black, IsAntialias = true };
        var glyphs = new List<Glyph>();
        var cache = new Dictionary<Rune, Glyph>();

        foreach (var rune in message.Text.EnumerateRunes())
        {
            if (rune == Rune.ReplacementChar || font.GetGlyph(rune.Value) == 0)
                throw new RuneScapeRenderException("The message contains a character this font cannot display.");

            if (!cache.TryGetValue(rune, out var glyph))
            {
                glyph = Rasterize(rune.ToString(), font, paint);
                cache.Add(rune, glyph);
            }
            glyphs.Add(glyph);
        }

        var textWidth = glyphs.Sum(g => g.Width);
        var width = message.Motion == "scroll" ? 160 : textWidth + 20;
        if (width * Scale > MaxWidth)
            throw new RuneScapeRenderException("The message is too wide to render.");

        var frames = message.Motion == "none" && !message.Color.StartsWith("flash", StringComparison.Ordinal)
                     && !message.Color.StartsWith("glow", StringComparison.Ordinal) ? 1 : FrameCount;
        using var images = new MagickImageCollection();
        var pixelSettings = new PixelReadSettings((uint)(width * Scale), Height * Scale, StorageType.Char, PixelMapping.RGB);
        for (var frame = 0; frame < frames; frame++)
        {
            var pixels = new byte[width * Scale * Height * Scale * 3];
            for (var i = 0; i < pixels.Length; i += 3)
            {
                pixels[i] = (byte)Stone[0];
                pixels[i + 1] = (byte)Stone[1];
                pixels[i + 2] = (byte)Stone[2];
            }

            var time = frame * 150.0 / frames;
            var phase = frame * Math.PI * 10 / frames;
            var color = ColorAt(message.Color, time);
            DrawGlyphs(pixels, width, glyphs, message.Motion, textWidth, frame, frames, time, phase, 1, 0);
            DrawGlyphs(pixels, width, glyphs, message.Motion, textWidth, frame, frames, time, phase, 0, color);

            var image = new MagickImage(pixels, pixelSettings)
            {
                AnimationDelay = 4,
                AnimationIterations = 0,
                GifDisposeMethod = GifDisposeMethod.Background
            };
            images.Add(image);
        }

        using var output = new MemoryStream();
        images.Write(output, MagickFormat.Gif);
        if (output.Length > MaxFileSize)
            throw new RuneScapeRenderException("The generated GIF is too large to upload.");
        return output.ToArray();
    }

    private static Glyph Rasterize(string text, SKFont font, SKPaint paint)
    {
        using var bitmap = new SKBitmap(24, 24);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);
        canvas.DrawText(text, 2, 17, font, paint);
        var points = new List<(int X, int Y)>();
        for (var y = 0; y < 24; y++)
        for (var x = 0; x < 24; x++)
            if (bitmap.GetPixel(x, y).Alpha > 110)
                points.Add((x - 2, y - 4));
        return new Glyph(Math.Max(1, (int)Math.Round(font.MeasureText(text, paint))), points);
    }

    private static void DrawGlyphs(byte[] pixels, int width, List<Glyph> glyphs, string motion, int textWidth,
                                   int frame, int frames, double time, double phase, int offset, int color)
    {
        var cursor = motion == "scroll" ? (int)Math.Round(width - (width + textWidth) * (double)frame / frames) : 10;
        for (var index = 0; index < glyphs.Count; index++)
        {
            var dx = motion == "wave2" ? Math.Sin(index / 5.0 + phase) * 5 : 0;
            var dy = motion switch
            {
                "wave" => Math.Sin(index / 2.0 + phase) * 5,
                "wave2" => Math.Sin(index / 3.0 + phase) * 5,
                "shake" => Math.Sin(index / 1.5 + time) * Math.Max(0, 7 - time / 8),
                "slide" when time < 25 => -Height * (1 - time / 25),
                "slide" when time > 125 => Height * (time - 125) / 25,
                _ => 0
            };
            foreach (var (x, y) in glyphs[index].Points)
            {
                var px = cursor + x + offset + (int)Math.Round(dx);
                var py = 9 + y + offset + (int)Math.Round(dy);
                if (px < 0 || px >= width || py < 0 || py >= Height)
                    continue;

                for (var sy = 0; sy < Scale; sy++)
                for (var sx = 0; sx < Scale; sx++)
                {
                    var position = ((py * Scale + sy) * width * Scale + px * Scale + sx) * 3;
                    pixels[position] = (byte)(color >> 16);
                    pixels[position + 1] = (byte)(color >> 8);
                    pixels[position + 2] = (byte)color;
                }
            }
            cursor += glyphs[index].Width;
        }
    }

    private static int ColorAt(string color, double time)
    {
        var flash = time / 150 * 8 % 1 < 0.5;
        return color switch
        {
            "yellow" => 0xffff00,
            "red" => 0xff0000,
            "green" => 0x00ff00,
            "cyan" => 0x00ffff,
            "purple" => 0xff00ff,
            "white" => 0xffffff,
            "flash1" => flash ? 0xff0000 : 0xffff00,
            "flash2" => flash ? 0x0000ff : 0x00ffff,
            "flash3" => flash ? 0x00b000 : 0x80ff80,
            "glow1" => Interpolate([0xff0000, 0xffff00, 0x00ff00, 0x00ffff], time),
            "glow2" => Interpolate([0xff0000, 0xff00ff, 0x0000ff], time),
            "glow3" => Interpolate([0xffffff, 0x00ff00, 0xffffff, 0x00ffff], time),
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
            result |= (int)Math.Round(((start >> shift) & 255) * (1 - fraction) + ((end >> shift) & 255) * fraction) << shift;
        return result;
    }

    private sealed record Glyph(int Width, List<(int X, int Y)> Points);
}
