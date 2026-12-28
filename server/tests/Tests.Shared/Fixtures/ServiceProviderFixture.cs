using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Minio;
using Audex.Application.Extensions;
using Audex.Application.Interfaces.FileStorage;
using Audex.Application.Services.FileStorage;
using Audex.Infrastructure.Database;
using Audex.Infrastructure.Interfaces.Database;
using Audex.Infrastructure.Extensions;
using Audex.Infrastructure.Interfaces.Messages;
using Audex.Application.Interfaces.Integrations.Crypto;
using Audex.Application.Interfaces.Integrations.Indices;
using Audex.Application.Interfaces.Integrations.Oil;
using Audex.Application.Interfaces.Integrations.Stock;
using Audex.Infrastructure.Interfaces.DatabaseBackup;
using Audex.Tests.Shared.Mock;
using Testcontainers.Minio;
using Testcontainers.PostgreSql;
using Xunit;

namespace Audex.Tests.Shared.Fixtures
{
    public class ServiceProviderFixture : IAsyncLifetime
    {
        private const string RustFsConfigurationPrefix = "AUDEX_TEST_RUSTFS_FileStorage__";

        private readonly PostgreSqlContainer _postgresContainer = new PostgreSqlBuilder("postgres:17")
            .Build();

        private readonly MinioContainer _minioContainer = new MinioBuilder("minio/minio")
            .Build();

        public IServiceProvider ServiceProvider { get; private set; } = null!;

        public string ConnectionString => $"{_postgresContainer.GetConnectionString()};Pooling=true;MinPoolSize=1;Application Name=AudexTests;Enlist=false;";

        public string MinioEndpoint => _minioContainer.GetConnectionString().Replace("http://", "").Replace("https://", "");
        public string MinioAccessKey => _minioContainer.GetAccessKey();
        public string MinioSecretKey => _minioContainer.GetSecretKey();

        public async ValueTask InitializeAsync()
        {
            await Task.WhenAll(_postgresContainer.StartAsync(), _minioContainer.StartAsync());

            var services = new ServiceCollection();

            var inMemorySettings = new Dictionary<string, string?> {
                {"Auth:Issuer", "AudexApp"},
                {"Auth:Audience", "AudexAppUsers"},
                {"Auth:Secret", "SuperSecretKeyForJwtTokenGeneration12345!"},
                {"FileStorage:Endpoint", MinioEndpoint},
                {"FileStorage:UseSsl", "false"},
                {"FileStorage:User", MinioAccessKey},
                {"FileStorage:Password", MinioSecretKey},
                {"DB:ConnectionString", ConnectionString}
            };

            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(inMemorySettings)
                .Build();

            services.AddSingleton<IConfiguration>(configuration);
            services.AddHttpClient();
            services.AddApplicationServices();
            services.AddInfrastructureServices();

            services.AddSingleton<IDatabaseBackupProvider, TestDatabaseBackupProvider>();
            services.AddScoped<ICryptoConnector, TestCryptoConnector>();
            services.AddSingleton<IStockConnector, MockStockConnector>();
            services.AddSingleton<IOilConnector, MockOilConnector>();
            services.AddSingleton<IIndicesConnector, MockIndicesConnector>();

            services.AddMinio(configureClient => configureClient
                .WithEndpoint(MinioEndpoint)
                .WithSSL(false)
                .WithCredentials(MinioAccessKey, MinioSecretKey)
                .Build());

            services.AddScoped<IServerNotifier, TestServerNotifier>();

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseNpgsql(ConnectionString));

            services.AddTickerQConfiguration();

            services.AddScoped<IUnitOfWork, UnitOfWork>();

            ServiceProvider = services.BuildServiceProvider();

            using var scope = ServiceProvider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await db.Database.MigrateAsync();
        }

        public async ValueTask DisposeAsync()
        {
            await Task.WhenAll(_postgresContainer.DisposeAsync().AsTask(), _minioContainer.DisposeAsync().AsTask());
        }

        public ApplicationDbContext CreateDbContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseNpgsql(ConnectionString)
                .Options;

            return new ApplicationDbContext(options);
        }

        public IMinioClient CreateMinioClient()
        {
            return CreateMinioClient(MinioEndpoint, false, MinioAccessKey, MinioSecretKey);
        }

        public static IMinioClient CreateRustFsClient(out Uri endpoint)
        {
            var endpointAddress = ReadRustFsSetting("Endpoint");
            if (!bool.TryParse(ReadRustFsSetting("UseSsl"), out var useSsl))
            {
                throw new InvalidOperationException($"{RustFsConfigurationPrefix}UseSsl must be true or false.");
            }

            var scheme = useSsl ? Uri.UriSchemeHttps : Uri.UriSchemeHttp;
            if (!Uri.TryCreate($"{scheme}://{endpointAddress}", UriKind.Absolute, out var configuredEndpoint)
                || !configuredEndpoint.IsLoopback || configuredEndpoint.IsDefaultPort
                || !string.Equals(endpointAddress, configuredEndpoint.Authority, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"{RustFsConfigurationPrefix}Endpoint must be a loopback host and non-default port, such as 127.0.0.1:19000.");
            }

            endpoint = configuredEndpoint;
            return CreateMinioClient(endpoint.Authority, useSsl, ReadRustFsSetting("User"), ReadRustFsSetting("Password"));
        }

        private static string ReadRustFsSetting(string key)
        {
            var name = RustFsConfigurationPrefix + key;
            var value = Environment.GetEnvironmentVariable(name);
            return !string.IsNullOrWhiteSpace(value)
                ? value
                : throw new InvalidOperationException($"Set {name} for the isolated RustFS test run.");
        }

        private static IMinioClient CreateMinioClient(string endpoint, bool useSsl, string accessKey, string secretKey)
        {
            return new MinioClient()
                .WithEndpoint(endpoint)
                .WithSSL(useSsl)
                .WithCredentials(accessKey, secretKey)
                .Build();
        }

        public IFileStorageService CreateFileStorageService()
        {
            return new FileStorageService(CreateMinioClient());
        }
    }
}
