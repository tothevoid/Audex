using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using InfrastructureManager.Application.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Minio;
using Minio.DataModel;
using Minio.DataModel.Args;
using Minio.DataModel.Result;
using NSubstitute;
using Xunit;

namespace InfrastructureManager.Application.Tests.Services
{
    public class S3BackupServiceTests
    {
        private readonly IMinioClient _minio;
        private readonly S3BackupService _service;

        public S3BackupServiceTests()
        {
            _minio = Substitute.For<IMinioClient>();
            _service = new S3BackupService(_minio, NullLogger<S3BackupService>.Instance);
        }

        [Fact]
        public void ExcludedBuckets_Should_Contain_Backups()
        {
            S3BackupService.ExcludedBuckets.Should().Contain("backups");
            S3BackupService.ExcludedBuckets.Should().Contain("BACKUPS");
        }

        [Fact]
        public async Task ExportObjectsToArchiveAsync_Should_Skip_Excluded_Buckets()
        {
            // Arrange
            var listResult = new ListAllMyBucketsResult
            {
                Buckets = new System.Collections.ObjectModel.Collection<Bucket>
                {
                    new() { Name = "backups" },
                    new() { Name = "BACKUPS" }
                }
            };

            _minio.ListBucketsAsync(Arg.Any<CancellationToken>())
                .Returns(Task.FromResult(listResult));

            using var memoryStream = new MemoryStream();
            using var zip = new ZipArchive(memoryStream, ZipArchiveMode.Create, leaveOpen: true);

            // Act
            var result = await _service.ExportObjectsToArchiveAsync(zip, CancellationToken.None);

            // Assert
            result.Should().NotBeNull();
            result.ObjectsCount.Should().Be(0);
            result.IncludedBuckets.Should().BeEmpty();
        }

        [Fact]
        public async Task RestoreObjectsFromArchiveAsync_Should_Skip_Non_S3_Entries()
        {
            // Arrange
            using var memoryStream = new MemoryStream();
            using (var zip = new ZipArchive(memoryStream, ZipArchiveMode.Create, leaveOpen: true))
            {
                var entry = zip.CreateEntry("database.sql");
                using var writer = new StreamWriter(entry.Open());
                writer.Write("SELECT 1;");
            }
            memoryStream.Position = 0;

            using var readZip = new ZipArchive(memoryStream, ZipArchiveMode.Read);

            // Act
            await _service.RestoreObjectsFromArchiveAsync(readZip, CancellationToken.None);

            // Assert
            await _minio.DidNotReceive().PutObjectAsync(Arg.Any<PutObjectArgs>(), Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task RestoreObjectsFromArchiveAsync_Should_Create_Bucket_If_Not_Exists_And_Put_Object()
        {
            // Arrange
            using var memoryStream = new MemoryStream();
            using (var zip = new ZipArchive(memoryStream, ZipArchiveMode.Create, leaveOpen: true))
            {
                var entry = zip.CreateEntry("s3/icons/usd.png");
                using var writer = new StreamWriter(entry.Open());
                writer.Write("FAKE_IMAGE_DATA");
            }
            memoryStream.Position = 0;

            using var readZip = new ZipArchive(memoryStream, ZipArchiveMode.Read);

            _minio.BucketExistsAsync(Arg.Any<BucketExistsArgs>(), Arg.Any<CancellationToken>())
                .Returns(Task.FromResult(false));

            // Act
            await _service.RestoreObjectsFromArchiveAsync(readZip, CancellationToken.None);

            // Assert
            await _minio.Received(1).MakeBucketAsync(Arg.Any<MakeBucketArgs>(), Arg.Any<CancellationToken>());
            await _minio.Received(1).PutObjectAsync(Arg.Any<PutObjectArgs>(), Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task RestoreObjectsFromArchiveAsync_Should_Restore_Saved_Content_Type_For_Extensionless_Objects()
        {
            const string iconContent = """<svg xmlns="http://www.w3.org/2000/svg"/>""";
            using var archiveStream = new MemoryStream();
            using (var zip = new ZipArchive(archiveStream, ZipArchiveMode.Create, leaveOpen: true))
            {
                using (var writer = new StreamWriter(zip.CreateEntry("s3/transaction-type/transaction-icon").Open()))
                {
                    writer.Write(iconContent);
                }

                using var metadataWriter = new StreamWriter(zip.CreateEntry("s3-content-types.json").Open());
                metadataWriter.Write("""{"s3/transaction-type/transaction-icon":"image/svg+xml"}""");
            }
            archiveStream.Position = 0;
            using var backup = new ZipArchive(archiveStream, ZipArchiveMode.Read);
            using var handler = new RestoreRequestHandler();
            using var httpClient = new HttpClient(handler);
            using var minio = new MinioClient()
                .WithEndpoint("localhost:9000")
                .WithCredentials("test-access-key", "test-secret-key")
                .WithRegion("us-east-1")
                .WithHttpClient(httpClient)
                .Build();
            var service = new S3BackupService(minio, NullLogger<S3BackupService>.Instance);

            await service.RestoreObjectsFromArchiveAsync(backup, CancellationToken.None);

            handler.UploadContentType.Should().Be("image/svg+xml");
            handler.UploadBody.Should().Be(iconContent);
        }

        private sealed class RestoreRequestHandler : HttpMessageHandler
        {
            public string? UploadContentType { get; private set; }
            public string? UploadBody { get; private set; }

            protected override async Task<HttpResponseMessage> SendAsync(
                HttpRequestMessage request, CancellationToken cancellationToken)
            {
                if (request.Method == HttpMethod.Put && request.Content != null)
                {
                    UploadContentType = request.Content.Headers.ContentType?.MediaType;
                    UploadBody = await request.Content.ReadAsStringAsync(cancellationToken);
                }

                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("") };
            }
        }
    }
}
