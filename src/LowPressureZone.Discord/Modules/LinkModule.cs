using System.Diagnostics;
using Discord.Commands;
using LowPressureZone.Core;

namespace LowPressureZone.Discord.Modules;

public class LinkModule : ModuleBase<SocketCommandContext>
{
    [Command("link")]
    [Summary("Looks up the listen/purchase link of a track.")]
    public async Task LinkAsync([Remainder] string track)
    {
        var parsed = ParseTrack(track);
        if (parsed.IsError)
        {
            await ReplyAsync(parsed.Error);
            return;
        }

        return;
    }

    private Result<(string Artist, string Title), string> ParseTrack(string track)
    {
        var hyphens = track.Count('-');
        var hyphenIndex = track.IndexOf('-');
        if (hyphens == 0)
        {
            return Results.Err<(string Artist, string Title)>(FormatError);
        }

        if (hyphens == 1 && hyphenIndex > 0 && hyphenIndex < track.Length - 1)
        {
            var artist = track[..hyphenIndex].Trim();
            var title = track[(hyphenIndex + 1)..].Trim();
            return Results.Ok((artist, title));
        }

        var split = track.Split(" - ");
        if (split.Length != 2)
        {
            return Results.Err<(string Artist, string Title)>(FormatError);
        }
        
        return Results.Ok((split[0].Trim(), split[1].Trim()));
    }

    private const string FormatError = "Track must be in the format 'Artist - Title'";
}