namespace LowPressureZone.Discord.RuneScape;

internal interface IRuneScapeInteraction
{
    Task RespondErrorAsync(string message);
    Task DeferAsync();
    Task SendGifAsync(System.IO.Stream gif);
    Task FollowupErrorAsync(string message);
}