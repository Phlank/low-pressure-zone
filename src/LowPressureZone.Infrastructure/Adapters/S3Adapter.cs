using Amazon.S3;
using Amazon.S3.Model;
using FastEndpoints;
using LowPressureZone.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

namespace LowPressureZone.Infrastructure.Adapters;

[RegisterService<IS3Adapter>(LifeTime.Singleton)]
public class S3Adapter(IAmazonS3 s3, IOptions<AwsConfiguration> awsConfig) : IS3Adapter
{
    public Task<PutObjectResponse> PutObjectAsync(string localPath, string s3Path, CancellationToken ct) =>
        s3.PutObjectAsync(new PutObjectRequest
                          {
                              FilePath = localPath,
                              BucketName = awsConfig.Value.S3Bucket,
                              Key = s3Path,
                          },
                          ct);

    public Task<PutObjectResponse> PutObjectAsync(
        string localPath,
        string s3Path,
        string contentType,
        CancellationToken ct) =>
        s3.PutObjectAsync(new PutObjectRequest
                          {
                              FilePath = localPath,
                              BucketName = awsConfig.Value.S3Bucket,
                              Key = s3Path,
                              ContentType = contentType,
                          },
                          ct);

    public Task<DeleteObjectResponse> DeleteObjectAsync(string path, CancellationToken ct) =>
        s3.DeleteObjectAsync(new DeleteObjectRequest
                             {
                                 BucketName = awsConfig.Value.S3Bucket,
                                 Key = path,
                             },
                             ct);

    public Task<GetObjectResponse> GetObjectAsync(string path, CancellationToken ct) =>
        s3.GetObjectAsync(new GetObjectRequest
                          {
                              BucketName = awsConfig.Value.S3Bucket,
                              Key = path,
                          },
                          ct);
}