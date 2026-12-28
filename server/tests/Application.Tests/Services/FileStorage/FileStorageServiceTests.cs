using Microsoft.AspNetCore.Http;
using Audex.Application.Interfaces.FileStorage;
using Audex.Application.Services.FileStorage;
using Audex.Tests.Shared.Fixtures;
using Minio.DataModel.Args;
using Minio.Exceptions;
using System.Net;
using System.Text;
using Xunit;

namespace Audex.Application.Tests.Services.FileStorage
{
    [Trait("Category", "S3")]
    public class FileStorageServiceTests : TestBase
    {
        private readonly IFileStorageService _fileStorageService;

        public FileStorageServiceTests(ServiceProviderFixture fixture) : base(fixture)
        {
            _fileStorageService = fixture.CreateFileStorageService();
        }

        [Fact]
        public async Task UploadFileAsync_WhenBucketDoesNotExist_ShouldCreateBucketAndUploadFile()
        {
            var bucketName = $"test-bucket-{Guid.NewGuid():N}";
            var key = $"file-{Guid.NewGuid():N}.txt";
            var formFile = CreateFormFile("Hello MinIO", "test.txt", "text/plain");

            await _fileStorageService.UploadFileAsync(bucketName, formFile, key);

            var url = await _fileStorageService.GetFileUrlAsync(bucketName, key);

            Assert.NotNull(url);
            Assert.Contains(bucketName, url);
            Assert.Contains(key, url);
        }

        [Fact]
        public async Task GetFileStreamAsync_ShouldReturnFileContentDto()
        {
            var bucketName = $"test-bucket-{Guid.NewGuid():N}";
            var key = $"file-{Guid.NewGuid():N}.png";
            var formFile = CreateFormFile("fake-image-bytes", "image.png", "image/png");

            await _fileStorageService.UploadFileAsync(bucketName, formFile, key);

            var fileDto = await _fileStorageService.GetFileStreamAsync(bucketName, key);

            Assert.NotNull(fileDto);
            Assert.NotNull(fileDto.Stream);
            Assert.Equal("image/png", fileDto.ContentType);
            Assert.True(fileDto.Stream.Length > 0);
        }

        [Fact]
        public async Task GetFileUrlAsync_ShouldReturnPresignedUrl()
        {
            var bucketName = $"test-bucket-{Guid.NewGuid():N}";
            var key = $"file-{Guid.NewGuid():N}.png";
            var formFile = CreateFormFile("fake-image-bytes", "image.png", "image/png");

            await _fileStorageService.UploadFileAsync(bucketName, formFile, key);

            var url = await _fileStorageService.GetFileUrlAsync(bucketName, key);

            Assert.False(string.IsNullOrWhiteSpace(url));
            Assert.StartsWith("http", url);
        }

        [Fact]
        public async Task DeleteFileAsync_WhenFileExists_ShouldRemoveObject()
        {
            var bucketName = $"test-bucket-{Guid.NewGuid():N}";
            var key = $"file-{Guid.NewGuid():N}.dat";
            var formFile = CreateFormFile("data-to-delete", "data.dat", "application/octet-stream");

            await _fileStorageService.UploadFileAsync(bucketName, formFile, key);

            var exception = await Record.ExceptionAsync(() => _fileStorageService.DeleteFileAsync(bucketName, key));

            Assert.Null(exception);
        }

        [Fact]
        public async Task DeleteFileAsync_WhenBucketOrKeyIsNullOrEmpty_ShouldHandleGracefully()
        {
            var exception1 = await Record.ExceptionAsync(() => _fileStorageService.DeleteFileAsync(string.Empty, "key"));
            var exception2 = await Record.ExceptionAsync(() => _fileStorageService.DeleteFileAsync("bucket", string.Empty));
            var exception3 = await Record.ExceptionAsync(() => _fileStorageService.DeleteFileAsync($"nonexistent-{Guid.NewGuid():N}", "key"));

            Assert.Null(exception1);
            Assert.Null(exception2);
            Assert.Null(exception3);
        }

        private static IFormFile CreateFormFile(string content, string fileName, string contentType)
        {
            var bytes = Encoding.UTF8.GetBytes(content);
            var stream = new MemoryStream(bytes);
            return new FormFile(stream, 0, bytes.Length, "file", fileName)
            {
                Headers = new HeaderDictionary(),
                ContentType = contentType
            };
        }
    }

    [Trait("Category", "S3")]
    [Trait("Provider", "RustFS")]
    public class RustFsFileStorageServiceTests(ITestOutputHelper output)
    {
        public static bool IsRustFsEnabled => Environment.GetEnvironmentVariable("AUDEX_TEST_RUSTFS") == "1";

        [Fact(Skip = "Set AUDEX_TEST_RUSTFS=1 to use the isolated RustFS endpoint.", SkipUnless = nameof(IsRustFsEnabled))]
        public async Task StoreSvgOnRustFs_ShouldRequireAuthorizationAndPreserveBytesAndContentTypeAsync()
        {
            var cancellationToken = TestContext.Current.CancellationToken;
            using var storageClient = ServiceProviderFixture.CreateRustFsClient(out var endpoint);
            using var httpClient = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false });
            var fileStorageService = new FileStorageService(storageClient);
            var bucketName = $"audex-rustfs-test-{Guid.NewGuid():N}";
            const string key = "icon";
            const string contentType = "image/svg+xml";
            var content = "<svg xmlns=\"http://www.w3.org/2000/svg\"><title>Audex</title></svg>"u8.ToArray();
            var bucket = new BucketExistsArgs().WithBucket(bucketName);
            var item = new StatObjectArgs().WithBucket(bucketName).WithObject(key);
            output.WriteLine($"RustFS endpoint {endpoint.GetLeftPart(UriPartial.Authority)}, test bucket {bucketName}");

            Assert.False(await storageClient.BucketExistsAsync(bucket, cancellationToken));

            try
            {
                await fileStorageService.UploadBytesAsync(bucketName, content, key, contentType, cancellationToken);
                Assert.True(await storageClient.BucketExistsAsync(bucket, cancellationToken));
                Assert.Equal(contentType, (await storageClient.StatObjectAsync(item, cancellationToken)).ContentType);

                var storedFile = await fileStorageService.GetFileStreamAsync(bucketName, key);
                Assert.NotNull(storedFile);
                Assert.Equal(contentType, storedFile.ContentType);
                await using var storedStream = storedFile.Stream;
                using var storedContent = new MemoryStream();
                await storedStream.CopyToAsync(storedContent, cancellationToken);
                Assert.Equal(content, storedContent.ToArray());

                var signedUri = new Uri(await fileStorageService.GetFileUrlAsync(bucketName, key));
                Assert.Equal(endpoint.GetLeftPart(UriPartial.Authority), signedUri.GetLeftPart(UriPartial.Authority));
                using var signedResponse = await httpClient.GetAsync(signedUri, cancellationToken);
                Assert.Equal(HttpStatusCode.OK, signedResponse.StatusCode);
                Assert.Equal(contentType, signedResponse.Content.Headers.ContentType?.MediaType);
                Assert.Equal(content, await signedResponse.Content.ReadAsByteArrayAsync(cancellationToken));

                var unsignedUri = new UriBuilder(signedUri) { Query = string.Empty }.Uri;
                using var unsignedResponse = await httpClient.GetAsync(unsignedUri, cancellationToken);
                Assert.Equal(HttpStatusCode.Forbidden, unsignedResponse.StatusCode);

                await fileStorageService.DeleteFileAsync(bucketName, key);
                await Assert.ThrowsAsync<ObjectNotFoundException>(() => storageClient.StatObjectAsync(item, cancellationToken));
            }
            finally
            {
                // Clean up the test bucket even if xUnit canceled the test.
                if (await storageClient.BucketExistsAsync(bucket, CancellationToken.None))
                {
                    await fileStorageService.DeleteFileAsync(bucketName, key);
                    await storageClient.RemoveBucketAsync(new RemoveBucketArgs().WithBucket(bucketName), CancellationToken.None);
                }
            }
        }
    }
}
