using System.Text;
using ImageMagick;
using SkiaSharp;

namespace LowPressureZone.Runescape;

public sealed class RuneScapeGifRenderer : IRuneScapeGifRenderer
{
    private const int Scale = 2;
    private const int Height = 36;
    private const int FrameCount = 75;
    private const int MaxWidth = 8192;
    private const int MaxFileSize = 8 * 1024 * 1024;
    private static readonly int[] Stone = [0x4a, 0x42, 0x34];

    private static readonly RunescapeMessageColor[] FlashColors = new[]
        { RunescapeMessageColor.Flash1, RunescapeMessageColor.Flash2, RunescapeMessageColor.Flash3 };
    private static readonly RunescapeMessageColor[] GlowColors = new[]
        { RunescapeMessageColor.Glow1, RunescapeMessageColor.Glow2, RunescapeMessageColor.Glow3 };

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
        var width = message.Motion == RunescapeMessageMotion.Scroll ? 160 : textWidth + 20;
        if (width * Scale > MaxWidth)
            throw new RuneScapeRenderException("The message is too wide to render.");

        var frames = message.Motion == RunescapeMessageMotion.None
                     && !message.Color.ToString().StartsWith("flash", StringComparison.Ordinal)
                     && !message.Color.ToString().StartsWith("glow", StringComparison.Ordinal)
                         ? 1
                         : FrameCount;
        using var images = new MagickImageCollection();
        var pixelSettings =
            new PixelReadSettings((uint)(width * Scale), Height * Scale, StorageType.Char, PixelMapping.RGB);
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
            var color = message.Color.InterpolateValue(time);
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

    private static void DrawGlyphs(byte[] pixels,
                                   int width,
                                   List<Glyph> glyphs,
                                   RunescapeMessageMotion motion,
                                   int textWidth,
                                   int frame,
                                   int frames,
                                   double time,
                                   double phase,
                                   int offset,
                                   int color)
    {
        var cursor = motion == RunescapeMessageMotion.Scroll ?
                         (int)Math.Round(width - (width + textWidth) * (double)frame / frames)
                         : 10;
        for (var index = 0; index < glyphs.Count; index++)
        {
            var dx = motion == RunescapeMessageMotion.Wave2 ? Math.Sin(index / 5.0 + phase) * 5 : 0;
            var dy = motion switch
            {
                RunescapeMessageMotion.Wave => Math.Sin(index / 2.0 + phase) * 5,
                RunescapeMessageMotion.Wave2 => Math.Sin(index / 3.0 + phase) * 5,
                RunescapeMessageMotion.Shake => Math.Sin(index / 1.5 + time) * Math.Max(0, 7 - time / 8),
                RunescapeMessageMotion.Slide when time < 25 => -Height * (1 - time / 25),
                RunescapeMessageMotion.Slide when time > 125 => Height * (time - 125) / 25,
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

    private sealed record Glyph(int Width, List<(int X, int Y)> Points);
}