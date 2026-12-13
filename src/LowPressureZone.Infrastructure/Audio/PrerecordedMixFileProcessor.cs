using FastEndpoints;
using FFMpegCore;
using LowPressureZone.Core;
using LowPressureZone.Core.Domain;

namespace LowPressureZone.Infrastructure.Audio;

[RegisterService<PrerecordedMixFileProcessor>(LifeTime.Scoped)]
public sealed class PrerecordedMixFileProcessor(MediaAnalyzer mediaAnalyzer, Mp3Processor mp3Processor)
{
    public const string FileField = "File";
    private const int PrerecordedDurationMinutesTolerance = 2;

    /// <summary>
    ///     Reads the file with ffprobe and checks it against the slot duration and the audio quality requirements. The
    ///     file is left untouched so a failed check can be retried.
    /// </summary>
    public async Task<DomainResult<IMediaAnalysis>> AnalyzeAndValidateAsync(
        string filePath,
        long fileLength,
        int slotDurationHours,
        CancellationToken ct = default)
    {
        var analysisResult = await mediaAnalyzer.AnalyzeAsync(filePath, ct);
        if (analysisResult.IsError)
            return DomainResult.Err<IMediaAnalysis>([new RuleError(analysisResult.Error, FileField)]);

        var analysis = analysisResult.Value;
        var failures = ValidateMediaAnalysis(analysis, fileLength, slotDurationHours);
        if (failures.Count != 0)
            return DomainResult.Err<IMediaAnalysis>([.. failures.Select(failure => new RuleError(failure, FileField))]);

        return DomainResult.Ok(analysis);
    }

    /// <summary>
    ///     Converts the file to a 320kbps mp3, or strips the metadata if it already is an mp3. Returns the path of the
    ///     new file; the input file is left for the caller to delete.
    /// </summary>
    public async Task<DomainResult<string>> ConvertToMp3Async(string inputFilePath, CancellationToken ct = default)
    {
        var analysisResult = await mediaAnalyzer.AnalyzeAsync(inputFilePath, ct);
        if (analysisResult.IsError)
            return DomainResult.Err<string>([new RuleError(analysisResult.Error, FileField)]);

        var audioStreams = analysisResult.Value.AudioStreams;
        if (audioStreams.Count != 1)
            return DomainResult.Err<string>([new RuleError("Expected a single audio stream in file.", FileField)]);

        var processResult = audioStreams[0].CodecName == "mp3"
                                ? await mp3Processor.StripMp3MetadataAsync(inputFilePath)
                                : await mp3Processor.ConvertFileToMp3Async(inputFilePath);

        return processResult.IsError
                   ? DomainResult.Err<string>([new RuleError(processResult.Error, FileField)])
                   : DomainResult.Ok(processResult.Value);
    }

    public static List<string> ValidateMediaAnalysis(IMediaAnalysis analysis, long fileLength, int slotDurationHours)
    {
        List<string> failures = [];
        var slotDuration = TimeSpan.FromHours(slotDurationHours);
        var tolerance = TimeSpan.FromMinutes(PrerecordedDurationMinutesTolerance);
        if (analysis.Duration < slotDuration - tolerance || analysis.Duration > slotDuration + tolerance)
            failures.Add("Media file duration does not match the specified timeslot duration. Ensure it is +/- 2 minutes from the timeslot duration.");

        failures.AddRange(AudioQualityValidator.ValidateAudioQuality(analysis, fileLength, FileField)
                                               .Select(failure => failure.ErrorMessage));
        return failures;
    }
}
