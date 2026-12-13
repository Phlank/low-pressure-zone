using System.Net;
using System.Net.Http.Headers;
using System.Text;
using LowPressureZone.Api.IntegrationTests.Infrastructure;
using LowPressureZone.Api.Services.Files;

namespace LowPressureZone.Api.IntegrationTests.Uploads;

public sealed class MixUploadStoreTests(ApiFixture app) : ApiTestBase(app)
{
    private const string Route = "/api/uploads";

    private IMixUploadStore Store => App.Services.GetRequiredService<IMixUploadStore>();

    [Fact]
    public async Task Anonymous_user_cannot_create_upload()
    {
        var response = await SendCreateAsync(App.CreateClient(), 4, "mix.flac");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Completed_upload_resolves_with_file_details()
    {
        var user = await App.CreateUserAsync("performer");
        var content = "complete"u8.ToArray();
        var uploadId = await UploadAsync(App.CreateClientFor(user), content, content.Length, "my mix.flac");

        var result = await Store.GetCompletedUploadAsync(user.Id, uploadId, TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Length.ShouldBe(content.Length);
        result.Value.FileName.ShouldBe("my mix.flac");
        (await File.ReadAllBytesAsync(result.Value.FilePath, TestContext.Current.CancellationToken)).ShouldBe(content);
    }

    [Fact]
    public async Task Partial_upload_is_not_complete()
    {
        var user = await App.CreateUserAsync("performer");
        var uploadId = await UploadAsync(App.CreateClientFor(user), "part"u8.ToArray(), 8, "mix.flac");

        var result = await Store.GetCompletedUploadAsync(user.Id, uploadId, TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.Error.ShouldBe("Upload is not complete.");
    }

    [Fact]
    public async Task Upload_is_not_found_for_other_user()
    {
        var owner = await App.CreateUserAsync("owner");
        var other = await App.CreateUserAsync("other");
        var content = "complete"u8.ToArray();
        var uploadId = await UploadAsync(App.CreateClientFor(owner), content, content.Length, "mix.flac");

        var result = await Store.GetCompletedUploadAsync(other.Id, uploadId, TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.Error.ShouldBe("Upload not found.");
    }

    [Fact]
    public async Task Unknown_upload_is_not_found()
    {
        var user = await App.CreateUserAsync("performer");

        var result = await Store.GetCompletedUploadAsync(user.Id, Guid.NewGuid(), TestContext.Current.CancellationToken);

        result.IsError.ShouldBeTrue();
        result.Error.ShouldBe("Upload not found.");
    }

    [Fact]
    public async Task Moving_to_processing_moves_data_and_removes_upload()
    {
        var user = await App.CreateUserAsync("performer");
        var content = "complete"u8.ToArray();
        var uploadId = await UploadAsync(App.CreateClientFor(user), content, content.Length, "mix.flac");
        var upload = (await Store.GetCompletedUploadAsync(user.Id, uploadId, TestContext.Current.CancellationToken))
            .Value;
        var mediaId = Guid.NewGuid();

        var result = await Store.MoveToProcessingAsync(upload, mediaId, TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(Store.GetProcessingFilePath(mediaId));
        (await File.ReadAllBytesAsync(result.Value, TestContext.Current.CancellationToken)).ShouldBe(content);
        Directory.EnumerateFiles(Store.GetUserUploadDirectory(user.Id), $"{uploadId:N}*").ShouldBeEmpty();
        (await Store.GetCompletedUploadAsync(user.Id, uploadId, TestContext.Current.CancellationToken))
            .Error.ShouldBe("Upload not found.");
    }

    private static async Task<Guid> UploadAsync(HttpClient client, byte[] content, long uploadLength, string fileName)
    {
        var createResponse = await SendCreateAsync(client, uploadLength, fileName);
        createResponse.StatusCode.ShouldBe(HttpStatusCode.Created);
        var location = createResponse.Headers.Location.ShouldNotBeNull().ToString();
        var uploadId = Guid.Parse(location[(location.LastIndexOf('/') + 1)..]);

        using var patch = new HttpRequestMessage(HttpMethod.Patch, $"{Route}/{uploadId:N}");
        patch.Headers.Add("Tus-Resumable", "1.0.0");
        patch.Headers.Add("Upload-Offset", "0");
        patch.Content = new ByteArrayContent(content);
        patch.Content.Headers.ContentType = new MediaTypeHeaderValue("application/offset+octet-stream");
        var patchResponse = await client.SendAsync(patch, TestContext.Current.CancellationToken);
        patchResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        return uploadId;
    }

    private static async Task<HttpResponseMessage> SendCreateAsync(HttpClient client, long uploadLength, string fileName)
    {
        using var create = new HttpRequestMessage(HttpMethod.Post, Route);
        create.Headers.Add("Tus-Resumable", "1.0.0");
        create.Headers.Add("Upload-Length", uploadLength.ToString());
        create.Headers.Add("Upload-Metadata", $"filename {Convert.ToBase64String(Encoding.UTF8.GetBytes(fileName))}");
        return await client.SendAsync(create, TestContext.Current.CancellationToken);
    }
}
