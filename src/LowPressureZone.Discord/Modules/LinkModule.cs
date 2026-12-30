using Discord;
using Discord.WebSocket;
using FastEndpoints;
using LowPressureZone.Core;
using LowPressureZone.TrackLookup.Lookup;
using LowPressureZone.TrackLookup.Matching;

namespace LowPressureZone.Discord.Modules;

[RegisterService<LinkModule>(LifeTime.Scoped)]
public class LinkModule(TrackLookupService lookup) : ISlashCommandModule
{
    public async Task ProcessSlashCommandAsync(SocketSlashCommand command)
    {
        var artist = command.Data.Options.First(o => o.Name == "artist").Value.ToString();
        var title = command.Data.Options.First(o => o.Name == "title").Value.ToString();
        if (string.IsNullOrWhiteSpace(artist) || string.IsNullOrWhiteSpace(title))
        {
            await command.RespondAsync(FormatError, ephemeral: true);
            return;
        }
        
        LookupResult result;
        await command.DeferAsync();
        result = await lookup.LookupAsync(new TrackQuery(artist, title));

        var url = result.Candidate?.Url;
        if (!result.Found || url is null)
        {
            await command.FollowupAsync($"Couldn't find a link for {artist} - {title}.", allowedMentions: AllowedMentions.None);
            return;
        }

        var label = result.Candidate!.Source ?? result.Source;
        var prefix = result.Verdict == MatchVerdict.Match ? "" : "Possible match: ";
        await command.FollowupAsync($"{prefix}{result.Candidate.Name}{(label is null ? "" : $" ({label})")}\n<{url}>", allowedMentions: AllowedMentions.None);
    }

    private const string FormatError = "Track must be in the format 'Artist - Title'";
}