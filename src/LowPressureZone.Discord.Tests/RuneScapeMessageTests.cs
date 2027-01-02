using Discord;
using LowPressureZone.Discord.Extensions;
using LowPressureZone.Discord.Modules;
using LowPressureZone.Runescape;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace LowPressureZone.Discord.Tests;

public class RuneScapeMessageTests
{
    [Theory]
    [InlineData("hello", "hello", "yellow", "none")]
    [InlineData("GLOW1:WaVe2:hello", "hello", "glow1", "wave2")]
    [InlineData("red:wave:green:slide:hello", "hello", "green", "slide")]
    [InlineData("red:unknown:wave:hello", "unknown:wave:hello", "red", "none")]
    [InlineData("unknown:red:hello", "unknown:red:hello", "yellow", "none")]
    [InlineData("red: @everyone", " @everyone", "red", "none")]
    [InlineData("café", "café", "yellow", "none")]
    public void ParsesPrefixesWithoutChangingText(string input, string text, string color, string motion)
    {
        RuneScapeMessage.TryParse(input, out var message).ShouldBeTrue();
        message.ShouldBe(new RuneScapeMessage(
            text,
            Enum.Parse<RunescapeMessageColor>(color, true),
            Enum.Parse<RunescapeMessageMotion>(motion, true)));
    }

    [Theory]
    [InlineData("yellow")]
    [InlineData("red")]
    [InlineData("green")]
    [InlineData("cyan")]
    [InlineData("purple")]
    [InlineData("white")]
    [InlineData("flash1")]
    [InlineData("flash2")]
    [InlineData("flash3")]
    [InlineData("glow1")]
    [InlineData("glow2")]
    [InlineData("glow3")]
    public void RecognizesColors(string color)
    {
        RuneScapeMessage.TryParse($"{color}:x", out var message).ShouldBeTrue();
        message!.Color.ShouldBe(Enum.Parse<RunescapeMessageColor>(color, true));
    }

    [Theory]
    [InlineData("wave")]
    [InlineData("wave2")]
    [InlineData("shake")]
    [InlineData("scroll")]
    [InlineData("slide")]
    public void RecognizesMotions(string motion)
    {
        RuneScapeMessage.TryParse($"{motion}:x", out var message).ShouldBeTrue();
        message!.Motion.ShouldBe(Enum.Parse<RunescapeMessageMotion>(motion, true));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("red:wave:  ")]
    public void RejectsEmptyMessages(string? input) => RuneScapeMessage.TryParse(input, out _).ShouldBeFalse();

    [Fact]
    public void LimitsFullInputIncludingPrefixes()
    {
        RuneScapeMessage.TryParse("red:" + new string('x', 156), out _).ShouldBeTrue();
        RuneScapeMessage.TryParse("red:" + new string('x', 157), out _).ShouldBeFalse();
    }

    [Fact]
    public void RegistersRequiredLimitedMessageOption()
    {
        var command = CommandHandler.RuneScapeCommand;
        command.Name.Value.ShouldBe("rs");
        var option = command.Options.Value.ShouldHaveSingleItem();
        option.Name.ShouldBe("message");
        option.Type.ShouldBe(ApplicationCommandOptionType.String);
        option.IsRequired.ShouldBe(true);
        option.MaxLength.ShouldBe(160);
    }

    [Fact]
    public void RegistersCommandModuleInDependencyInjection()
    {
        var builder = WebApplication.CreateBuilder();
        builder.AddDiscord();
        using var services = builder.Services.BuildServiceProvider();
        using var scope = services.CreateScope();
        scope.ServiceProvider.GetKeyedService<ISlashCommandModule>("rs").ShouldBeOfType<RuneScapeModule>();
    }
}
