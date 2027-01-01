using Microsoft.Extensions.Logging;

namespace LowPressureZone.Discord.RuneScape;

internal interface IRuneScapeInteraction
{
    Task RespondErrorAsync(string message);
    Task DeferAsync();
    Task SendGifAsync(System.IO.Stream gif);
    Task FollowupErrorAsync(string message);
}

internal sealed class RuneScapeCommandProcessor(IRuneScapeGifRenderer renderer, ILogger<RuneScapeCommandProcessor> logger)
{
    private static readonly SemaphoreSlim ProcessingLock = new(1, 1);

    public async Task ProcessAsync(string? input, IRuneScapeInteraction interaction)
    {
        if (!RuneScapeMessage.TryParse(input, out var message))
        {
            await interaction.RespondErrorAsync("Enter a message of up to 160 characters, including any effect prefixes.");
            return;
        }

        if (!await ProcessingLock.WaitAsync(0))
        {
            await interaction.RespondErrorAsync("A RuneScape GIF is already being generated. Please try again shortly.");
            return;
        }

        var deferred = false;
        try
        {
            await interaction.DeferAsync();
            deferred = true;
            var bytes = await Task.Run(() => renderer.Render(message!));
            using var gif = new MemoryStream(bytes, writable: false);
            await interaction.SendGifAsync(gif);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to generate or send a RuneScape GIF.");
            if (deferred)
            {
                var error = ex is RuneScapeRenderException ? ex.Message : "Couldn't generate or send the GIF. Please try again.";
                await interaction.FollowupErrorAsync(error);
            }
        }
        finally
        {
            ProcessingLock.Release();
        }
    }
}
