using System.Diagnostics;
using Discord;
using Discord.Commands;
using LowPressureZone.Core;
using LowPressureZone.TrackLookup.Lookup;
using LowPressureZone.TrackLookup.Matching;

namespace LowPressureZone.Discord.Modules;

public class LinkModule(TrackLookupService lookup) : ModuleBase<SocketCommandContext>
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

        var (artist, title) = parsed.Value;
        LookupResult result;
        using (Context.Channel.EnterTypingState())
        {
            result = await lookup.LookupAsync(new TrackQuery(artist, title));
        }

        var url = result.Candidate?.Url;
        if (!result.Found || url is null)
        {
            await ReplyAsync($"Couldn't find a link for {artist} - {title}.", allowedMentions: AllowedMentions.None);
            return;
        }

        var label = result.Candidate!.Source ?? result.Source;
        var prefix = result.Verdict == MatchVerdict.Match ? "" : "Possible match: ";
        await ReplyAsync($"{prefix}{result.Candidate.Name}{(label is null ? "" : $" ({label})")}\n<{url}>", allowedMentions: AllowedMentions.None);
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