using Minio;
using Minio.DataModel.Args;

namespace RoadReport.Api.Services;

// ห่อ MinIO SDK ไว้ชั้นเดียว เพื่อให้ส่วนอื่นของแอปรู้จักแค่ IStorageService
// วันที่ย้ายไป AWS S3 หรือ Azure Blob จะเปลี่ยนแค่ไฟล์นี้ไฟล์เดียว
public class MinioStorageService : IStorageService
{
    private readonly IMinioClient _client;
    private readonly string _bucket;
    private readonly string _publicBaseUrl;
    private readonly ILogger<MinioStorageService> _logger;

    public MinioStorageService(IConfiguration config, ILogger<MinioStorageService> logger)
    {
        _logger = logger;
        _bucket = config["Minio:Bucket"] ?? "road-repair";
        _publicBaseUrl = (config["Minio:PublicBaseUrl"] ?? "http://localhost:9000").TrimEnd('/');

        _client = new MinioClient()
            .WithEndpoint(config["Minio:Endpoint"] ?? "localhost:9000")
            .WithCredentials(config["Minio:AccessKey"], config["Minio:SecretKey"])
            .WithSSL(config.GetValue<bool>("Minio:UseSSL"))
            .Build();
    }

    public async Task EnsureBucketAsync(CancellationToken cancellationToken = default)
    {
        var exists = await _client.BucketExistsAsync(
            new BucketExistsArgs().WithBucket(_bucket), cancellationToken);

        if (!exists)
        {
            await _client.MakeBucketAsync(new MakeBucketArgs().WithBucket(_bucket), cancellationToken);
            _logger.LogInformation("สร้าง bucket {Bucket} ใน MinIO แล้ว", _bucket);
        }

        // policy นี้เปิดให้ "อ่าน" ไฟล์ในนี้ได้โดยไม่ต้อง login (s3:GetObject เท่านั้น)
        // การเขียน/ลบยังต้องใช้ access key อยู่ เลยปลอดภัยพอสำหรับรูปถนนที่ไม่ใช่ข้อมูลส่วนตัว
        // ข้อแลกเปลี่ยน: ใครที่ได้ URL ไปก็เปิดดูได้ ไม่มีการตรวจสิทธิ์
        var policy = $$"""
        {
          "Version": "2012-10-17",
          "Statement": [
            {
              "Effect": "Allow",
              "Principal": { "AWS": ["*"] },
              "Action": ["s3:GetObject"],
              "Resource": ["arn:aws:s3:::{{_bucket}}/*"]
            }
          ]
        }
        """;

        await _client.SetPolicyAsync(
            new SetPolicyArgs().WithBucket(_bucket).WithPolicy(policy), cancellationToken);
    }

    public async Task<string> UploadAsync(IFormFile file, string contentType, CancellationToken cancellationToken = default)
    {
        var objectKey = BuildObjectKey(contentType);

        await using var stream = file.OpenReadStream();

        await _client.PutObjectAsync(
            new PutObjectArgs()
                .WithBucket(_bucket)
                .WithObject(objectKey)
                .WithStreamData(stream)
                .WithObjectSize(file.Length)
                .WithContentType(contentType),
            cancellationToken);

        return objectKey;
    }

    public async Task DeleteAsync(string objectKey, CancellationToken cancellationToken = default)
    {
        await _client.RemoveObjectAsync(
            new RemoveObjectArgs().WithBucket(_bucket).WithObject(objectKey), cancellationToken);
    }

    public string BuildPublicUrl(string objectKey)
    {
        return $"{_publicBaseUrl}/{_bucket}/{objectKey}";
    }

    // key หน้าตา: requests/2026/11/11/3f9a1c82-....jpg
    //
    // สองเรื่องที่ตั้งใจทำ:
    //   1. ไม่เอาชื่อไฟล์เดิมของผู้ใช้มาใช้เลย เพราะคอลัมน์ object_key เป็น varchar
    //      ซึ่งเก็บภาษาไทยไม่ได้ (collation เป็น Latin1) ชื่อไฟล์ไทยจะกลายเป็น ?????
    //      และชื่อไฟล์จากผู้ใช้ยังเป็นช่องทาง path traversal ด้วย
    //   2. นามสกุลมาจาก content type ที่ตรวจสอบมาแล้วจริง ๆ ไม่ใช่จากชื่อไฟล์ที่ปลอมได้
    private static string BuildObjectKey(string contentType)
    {
        var now = DateTime.UtcNow;
        var extension = contentType switch
        {
            "image/jpeg" => ".jpg",
            "image/png" => ".png",
            "image/webp" => ".webp",
            _ => ".bin"
        };

        return $"requests/{now:yyyy}/{now:MM}/{now:dd}/{Guid.NewGuid():N}{extension}";
    }
}
