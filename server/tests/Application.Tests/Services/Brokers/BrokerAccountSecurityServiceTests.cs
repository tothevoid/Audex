using Microsoft.Extensions.DependencyInjection;
using Audex.Application.DTO.Brokers;
using Audex.Application.DTO.Securities;
using Audex.Application.Integrations.Stock.Moex.Model;
using Audex.Application.Interfaces.Brokers;
using Audex.Application.Interfaces.Integrations.Stock;
using Audex.Application.Interfaces.Securities;
using Audex.Application.Mappings;
using Audex.Application.Services.Brokers;
using Audex.Infrastructure.Constants;
using Audex.Infrastructure.Entities.Securities;
using Audex.Infrastructure.Interfaces.Database;
using Audex.Infrastructure.Interfaces.Messages;
using Audex.Shared.Constants;
using Moq;

namespace Audex.Application.Tests.Services.Brokers
{
    public class BrokerAccountSecurityServiceTests : TestBase
    {
        public BrokerAccountSecurityServiceTests(ServiceProviderFixture serviceProviderFixture) : base(serviceProviderFixture)
        {
        }

        [Fact]
        public async Task TestAddAndGetAll()
        {
            var (brokerAccountId, securityId) = await SetupDependencies();

            var addedId = await ExecuteScopeAsync(async sp =>
            {
                var service = sp.GetRequiredService<IBrokerAccountSecurityService>();
                return await service.AddAsync(new BrokerAccountSecurityDto
                {
                    BrokerAccountId = brokerAccountId,
                    SecurityId = securityId,
                    Quantity = 50,
                    Price = 100m
                });
            });

            Assert.NotEqual(Guid.Empty, addedId);

            var all = await ExecuteScopeAsync(async sp =>
            {
                var service = sp.GetRequiredService<IBrokerAccountSecurityService>();
                return await service.GetAllAsync();
            });

            Assert.NotNull(all);
            Assert.Contains(all, bas => bas.Id == addedId && bas.Quantity == 50);
        }

        [Fact]
        public async Task TestUpdate()
        {
            var (brokerAccountId, securityId) = await SetupDependencies();

            var addedId = await ExecuteScopeAsync(async sp =>
            {
                var service = sp.GetRequiredService<IBrokerAccountSecurityService>();
                return await service.AddAsync(new BrokerAccountSecurityDto
                {
                    BrokerAccountId = brokerAccountId,
                    SecurityId = securityId,
                    Quantity = 10,
                    Price = 120m
                });
            });

            await ExecuteScopeAsync(async sp =>
            {
                var service = sp.GetRequiredService<IBrokerAccountSecurityService>();
                await service.UpdateAsync(new BrokerAccountSecurityDto
                {
                    Id = addedId,
                    BrokerAccountId = brokerAccountId,
                    SecurityId = securityId,
                    Quantity = 30,
                    Price = 120m
                });
            });

            var all = await ExecuteScopeAsync(async sp =>
            {
                var service = sp.GetRequiredService<IBrokerAccountSecurityService>();
                return await service.GetAllAsync();
            });

            var updated = all.FirstOrDefault(bas => bas.Id == addedId);
            Assert.NotNull(updated);
            Assert.Equal(30, updated.Quantity);
        }

        [Fact]
        public async Task TestDelete()
        {
            var (brokerAccountId, securityId) = await SetupDependencies();

            var addedId = await ExecuteScopeAsync(async sp =>
            {
                var service = sp.GetRequiredService<IBrokerAccountSecurityService>();
                return await service.AddAsync(new BrokerAccountSecurityDto
                {
                    BrokerAccountId = brokerAccountId,
                    SecurityId = securityId,
                    Quantity = 10,
                    Price = 120m
                });
            });

            await ExecuteScopeAsync(async sp =>
            {
                var service = sp.GetRequiredService<IBrokerAccountSecurityService>();
                await service.DeleteAsync(addedId);
            });

            var allAfterDelete = await ExecuteScopeAsync(async sp =>
            {
                var service = sp.GetRequiredService<IBrokerAccountSecurityService>();
                return await service.GetAllAsync();
            });

            Assert.DoesNotContain(allAfterDelete, bas => bas.Id == addedId);
        }

        private async Task<(Guid brokerAccountId, Guid securityId)> SetupDependencies()
        {
            var brokerId = await ExecuteScopeAsync(async sp =>
            {
                var service = sp.GetRequiredService<IBrokerService>();
                return await service.AddAsync(new BrokerDto { Name = "BAS Broker" });
            });

            var typeId = await ExecuteScopeAsync(async sp =>
            {
                var service = sp.GetRequiredService<IBrokerAccountTypeService>();
                return await service.AddAsync(new BrokerAccountTypeDto { Name = "BAS Account Type" });
            });

            var brokerAccountId = await ExecuteScopeAsync(async sp =>
            {
                var service = sp.GetRequiredService<IBrokerAccountService>();
                return await service.AddAsync(new BrokerAccountDto
                {
                    Name = "BAS Account",
                    BrokerId = brokerId,
                    TypeId = typeId,
                    CurrencyId = CurrencyConstants.USD
                });
            });

            var secTypeId = await ExecuteScopeAsync(async sp =>
            {
                var service = sp.GetRequiredService<ISecurityTypeService>();
                return await service.AddAsync(new SecurityTypeDto { Name = "BAS Security Type" });
            });

            var securityId = await ExecuteScopeAsync(async sp =>
            {
                var service = sp.GetRequiredService<ISecurityService>();
                var sec = await service.AddAsync(new SecurityDto
                {
                    Name = "BAS Security",
                    Ticker = "BASS",
                    TypeId = secTypeId,
                    CurrencyId = CurrencyConstants.USD,
                    ActualPrice = 100m
                }, null);
                return sec.Data!.Id;
            });

            return (brokerAccountId, securityId);
        }
    }

    public class BrokerAccountSecurityServiceQuotationTests
    {
        [Fact]
        [Trait("Category", "SignalR")]
        public async Task PullQuotationsPublishesOriginalUtcPullDateToBrokerQuotesAsync()
        {
            var cancellationToken = TestContext.Current.CancellationToken;
            var security = new SecurityDto { Id = Guid.NewGuid(), Ticker = "BASS" };
            var marketData = new MarketDataRow { Ticker = security.Ticker, LastValue = 120m };
            var securityService = new Mock<ISecurityService>();
            securityService.Setup(service => service.GetAllAsync(true)).ReturnsAsync([security]);
            var stockConnector = new Mock<IStockConnector>();
            stockConnector.Setup(connector => connector.GetValuesByTickersAsync(
                It.IsAny<IEnumerable<SecurityDto>>(), cancellationToken)).ReturnsAsync([marketData]);

            var securityRepository = new Mock<IRepository<Security>>();
            securityRepository.Setup(repository => repository.GetByIdAsync(security.Id, null, false))
                .ReturnsAsync(new Security { Id = security.Id, Ticker = security.Ticker });
            var unitOfWork = new Mock<IUnitOfWork>();
            unitOfWork.Setup(work => work.CreateRepository<Security>()).Returns(securityRepository.Object);
            unitOfWork.Setup(work => work.CommitAsync()).Returns(Task.CompletedTask);

            var pullDate = default(DateTime);
            var pullQuotationsService = new Mock<IPullQuotationsService>();
            pullQuotationsService.Setup(service => service.UpdatePullDate(It.IsAny<DateTime>()))
                .Callback<DateTime>(date => pullDate = date);
            var notifier = new Mock<IServerNotifier>();
            var brokerAccountSecurityService = new BrokerAccountSecurityService(unitOfWork.Object, new ApplicationMapper(),
                stockConnector.Object, notifier.Object, securityService.Object, pullQuotationsService.Object);

            await brokerAccountSecurityService.PullQuotationsAsync(cancellationToken);

            Assert.Equal(DateTimeKind.Utc, pullDate.Kind);
            notifier.Verify(sender => sender.SendToGroupAsync(
                ServerNotificationGroups.BrokerQuotes,
                ServerNotificationEvents.QuotesRecalculated,
                It.Is<QuotesRecalculatedDto>(notification =>
                    notification.Date == pullDate && notification.Date.Kind == DateTimeKind.Utc)), Times.Once);
            notifier.VerifyNoOtherCalls();
        }
    }
}
