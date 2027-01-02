using LowPressureZone.Discord.RuneScape;
using LowPressureZone.Runescape;
using Microsoft.Extensions.Logging.Abstractions;

namespace LowPressureZone.Discord.Tests;

public class RuneScapeCommandProcessorTests
{
    [Fact]
    public async Task ValidMessageDefersAndSendsAttachment()
    {
        var interaction = new FakeInteraction();
        var processor = Create(new FakeRenderer(_ => [1, 2, 3]));
        await processor.ProcessAsync("red:hello", interaction);
        interaction.Events.ShouldBe(["defer", "file"]);
        interaction.File.ShouldBe(new byte[] { 1, 2, 3 });
    }

    [Fact]
    public async Task InvalidMessageRespondsWithoutDeferring()
    {
        var interaction = new FakeInteraction();
        await Create(new FakeRenderer(_ => throw new Exception())).ProcessAsync("red:  ", interaction);
        interaction.Events.ShouldBe(["error"]);
    }

    [Fact]
    public async Task ConcurrentRequestIsRejectedAndLockReleasedAfterFailure()
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new ManualResetEventSlim();
        var processor = Create(new FakeRenderer(_ =>
        {
            started.SetResult();
            release.Wait();
            throw new InvalidOperationException("private details");
        }));
        var first = new FakeInteraction();
        var running = processor.ProcessAsync("hello", first);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        try
        {
            var second = new FakeInteraction();
            await processor.ProcessAsync("hello", second);
            second.Events.ShouldBe(["error"]);
            second.Error.ShouldContain("already");
        }
        finally
        {
            release.Set();
        }
        await running;
        first.Events.ShouldBe(["defer", "followup-error"]);
        first.Error.ShouldNotContain("private details");
        var next = new FakeInteraction();
        await Create(new FakeRenderer(_ => [1])).ProcessAsync("hello", next);
        next.Events.ShouldBe(["defer", "file"]);
    }

    [Fact]
    public async Task UploadFailureReleasesLockAndReturnsSafeError()
    {
        var interaction = new FakeInteraction { FailUpload = true };
        await Create(new FakeRenderer(_ => [1])).ProcessAsync("hello", interaction);
        interaction.Events.ShouldBe(["defer", "file", "followup-error"]);
        var next = new FakeInteraction();
        await Create(new FakeRenderer(_ => [1])).ProcessAsync("hello", next);
        next.Events.ShouldBe(["defer", "file"]);
    }

    [Fact]
    public async Task DeferFailureReleasesLockWithoutSendingFollowup()
    {
        var interaction = new FakeInteraction { FailDefer = true };
        await Create(new FakeRenderer(_ => [1])).ProcessAsync("hello", interaction);
        interaction.Events.ShouldBe(["defer"]);
        var next = new FakeInteraction();
        await Create(new FakeRenderer(_ => [1])).ProcessAsync("hello", next);
        next.Events.ShouldBe(["defer", "file"]);
    }

    private static RuneScapeCommandProcessor Create(IRuneScapeGifRenderer renderer) =>
        new(renderer, NullLogger<RuneScapeCommandProcessor>.Instance);

    private sealed class FakeRenderer(Func<RuneScapeMessage, byte[]> render) : IRuneScapeGifRenderer
    {
        public byte[] Render(RuneScapeMessage message) => render(message);
    }

    private sealed class FakeInteraction : IRuneScapeInteraction
    {
        public List<string> Events { get; } = [];
        public byte[]? File { get; private set; }
        public string Error { get; private set; } = "";
        public bool FailUpload { get; init; }
        public bool FailDefer { get; init; }

        public Task RespondErrorAsync(string message)
        {
            Events.Add("error");
            Error = message;
            return Task.CompletedTask;
        }

        public Task DeferAsync()
        {
            Events.Add("defer");
            if (FailDefer)
                throw new InvalidOperationException();
            return Task.CompletedTask;
        }

        public async Task SendGifAsync(System.IO.Stream gif)
        {
            Events.Add("file");
            if (FailUpload)
                throw new InvalidOperationException();
            using var copy = new MemoryStream();
            await gif.CopyToAsync(copy);
            File = copy.ToArray();
        }

        public Task FollowupErrorAsync(string message)
        {
            Events.Add("followup-error");
            Error = message;
            return Task.CompletedTask;
        }
    }
}
