using ImageMagick;
using LowPressureZone.Runescape;

namespace LowPressureZone.Discord.Tests;

public class RuneScapeGifRendererTests
{
    private readonly RuneScapeGifRenderer _renderer = new();

    [Fact]
    public void DefaultIsAStoneBackgroundWithYellowText()
    {
        using var gif = Render("Hello");
        gif.Count.ShouldBe(1);
        gif[0].Height.ShouldBe(72u);
        gif[0].Width.ShouldBeGreaterThan(40u);
        var pixels = Pixels(gif[0]);
        pixels.Take(3).ShouldBe(new byte[] { 0x4a, 0x42, 0x34 });
        HasColor(pixels, 255, 255, 0).ShouldBeTrue();
        HasColor(pixels, 0, 0, 0).ShouldBeTrue();
    }

    [Theory]
    [InlineData("flash1", 255, 0, 0, 255, 255, 0)]
    [InlineData("flash2", 0, 0, 255, 0, 255, 255)]
    [InlineData("flash3", 0, 176, 0, 128, 255, 128)]
    public void FlashChangesColorAndLoops(string color, byte r1, byte g1, byte b1, byte r2, byte g2, byte b2)
    {
        using var gif = Render($"{color}:hello");
        gif.Count.ShouldBe(75);
        gif[0].AnimationDelay.ShouldBe(4u);
        gif[0].AnimationIterations.ShouldBe(0u);
        HasColor(Pixels(gif[0]), r1, g1, b1).ShouldBeTrue();
        HasColor(Pixels(gif[5]), r2, g2, b2).ShouldBeTrue();
    }

    [Theory]
    [InlineData("glow1")]
    [InlineData("glow2")]
    [InlineData("glow3")]
    [InlineData("wave")]
    [InlineData("wave2")]
    [InlineData("shake")]
    [InlineData("scroll")]
    [InlineData("slide")]
    public void EffectsChangeFrames(string effect)
    {
        using var gif = Render($"{effect}:Hello");
        gif.Count.ShouldBe(75);
        if (effect == "scroll")
            gif[0].Width.ShouldBe(320u);
        Pixels(gif[0]).SequenceEqual(Pixels(gif[10])).ShouldBeFalse();
    }

    [Fact]
    public void SupportsLongMessagesAndKnownUnicode()
    {
        using var gif = Render(new string('W', 159) + "é");
        gif.Count.ShouldBe(1);
        gif[0].Width.ShouldBeLessThanOrEqualTo(8192u);
    }

    [Fact]
    public void RendersMaximumLengthAnimatedMessage()
    {
        var input = "flash1:" + new string('W', 153);
        RuneScapeMessage.TryParse(input, out var message).ShouldBeTrue();
        var bytes = _renderer.Render(message!);
        bytes.Length.ShouldBeLessThan(8 * 1024 * 1024);
        using var gif = new MagickImageCollection(bytes);
        gif.Count.ShouldBe(75);
    }

    [Fact]
    public void RejectsUnsupportedCharacters()
    {
        var error = Should.Throw<RuneScapeRenderException>(() => _renderer.Render(
            new RuneScapeMessage("🦄", RunescapeMessageColor.Yellow, RunescapeMessageMotion.None)));
        error.Message.ShouldContain("cannot display");
    }

    private MagickImageCollection Render(string text)
    {
        RuneScapeMessage.TryParse(text, out var message).ShouldBeTrue();
        return new MagickImageCollection(_renderer.Render(message!));
    }

    private static byte[] Pixels(IMagickImage<byte> image)
    {
        using var pixels = image.GetPixels();
        return pixels.ToByteArray(PixelMapping.RGB)!;
    }

    private static bool HasColor(byte[] pixels, byte red, byte green, byte blue)
    {
        for (var i = 0; i < pixels.Length; i += 3)
            if (pixels[i] == red && pixels[i + 1] == green && pixels[i + 2] == blue)
                return true;
        return false;
    }
}
