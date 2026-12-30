using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Audex.Application.DTO.Securities;
using Audex.Application.Interfaces.Securities;
using Audex.Infrastructure.Constants;
using Audex.Infrastructure.Database;
using Audex.Infrastructure.Entities.Brokers;
using Audex.Infrastructure.Entities.Securities;

namespace Audex.Application.Tests.Services.Securities
{
    public class DividendServiceTests : TestBase
    {
        public DividendServiceTests(ServiceProviderFixture serviceProviderFixture) : base(serviceProviderFixture)
        {
        }

        [Fact]
        public async Task TestAddAndGetAll()
        {
            var securityId = await SetupSecurity();
            var today = DateOnly.FromDateTime(DateTime.Now);

            var dividendId = await ExecuteScopeAsync(async serviceProvider =>
            {
                var service = serviceProvider.GetRequiredService<IDividendService>();
                return await service.AddAsync(new DividendDto
                {
                    SecurityId = securityId,
                    Amount = 2.5m,
                    DeclarationDate = today.AddMonths(-1),
                    SnapshotDate = today
                });
            });

            Assert.NotEqual(Guid.Empty, dividendId);

            var pagedResult = await ExecuteScopeAsync(async serviceProvider =>
            {
                var service = serviceProvider.GetRequiredService<IDividendService>();
                return await service.GetAllAsync(new DividendFilterDto
                {
                    SecurityId = securityId,
                    PageIndex = 1,
                    RecordsQuantity = 10
                });
            });

            Assert.NotNull(pagedResult);
            Assert.Equal(1, pagedResult.TotalCount);
            Assert.Contains(pagedResult.Items, item => item.Id == dividendId && item.Amount == 2.5m);
        }

        [Fact]
        public async Task TestPagination()
        {
            var securityId = await SetupSecurity();
            var today = DateOnly.FromDateTime(DateTime.Now);

            for (int index = 1; index <= 5; index++)
            {
                await ExecuteScopeAsync(async serviceProvider =>
                {
                    var service = serviceProvider.GetRequiredService<IDividendService>();
                    await service.AddAsync(new DividendDto
                    {
                        SecurityId = securityId,
                        Amount = index * 1.5m,
                        DeclarationDate = today.AddDays(-index),
                        SnapshotDate = today.AddDays(-index)
                    });
                });
            }

            var pageOne = await ExecuteScopeAsync(async serviceProvider =>
            {
                var service = serviceProvider.GetRequiredService<IDividendService>();
                return await service.GetAllAsync(new DividendFilterDto
                {
                    SecurityId = securityId,
                    PageIndex = 1,
                    RecordsQuantity = 2
                });
            });

            Assert.Equal(2, pageOne.Items.Count());
            Assert.Equal(5, pageOne.TotalCount);

            var pageThree = await ExecuteScopeAsync(async serviceProvider =>
            {
                var service = serviceProvider.GetRequiredService<IDividendService>();
                return await service.GetAllAsync(new DividendFilterDto
                {
                    SecurityId = securityId,
                    PageIndex = 3,
                    RecordsQuantity = 2
                });
            });

            Assert.Single(pageThree.Items);
            Assert.Equal(5, pageThree.TotalCount);
        }

        [Fact]
        public async Task TestUpdate()
        {
            var securityId = await SetupSecurity();
            var today = DateOnly.FromDateTime(DateTime.Now);

            var dividendId = await ExecuteScopeAsync(async serviceProvider =>
            {
                var service = serviceProvider.GetRequiredService<IDividendService>();
                return await service.AddAsync(new DividendDto
                {
                    SecurityId = securityId,
                    Amount = 1.0m,
                    DeclarationDate = today,
                    SnapshotDate = today
                });
            });

            await ExecuteScopeAsync(async serviceProvider =>
            {
                var service = serviceProvider.GetRequiredService<IDividendService>();
                await service.UpdateAsync(new DividendDto
                {
                    Id = dividendId,
                    SecurityId = securityId,
                    Amount = 3.0m,
                    DeclarationDate = today,
                    SnapshotDate = today
                });
            });

            var pagedResult = await ExecuteScopeAsync(async serviceProvider =>
            {
                var service = serviceProvider.GetRequiredService<IDividendService>();
                return await service.GetAllAsync(new DividendFilterDto
                {
                    SecurityId = securityId,
                    PageIndex = 1,
                    RecordsQuantity = 10
                });
            });

            var updated = pagedResult.Items.FirstOrDefault(item => item.Id == dividendId);
            Assert.NotNull(updated);
            Assert.Equal(3.0m, updated.Amount);
        }

        [Fact]
        public async Task TestDelete()
        {
            var securityId = await SetupSecurity();
            var today = DateOnly.FromDateTime(DateTime.Now);

            var dividendId = await ExecuteScopeAsync(async serviceProvider =>
            {
                var service = serviceProvider.GetRequiredService<IDividendService>();
                return await service.AddAsync(new DividendDto
                {
                    SecurityId = securityId,
                    Amount = 1.0m,
                    DeclarationDate = today,
                    SnapshotDate = today
                });
            });

            await ExecuteScopeAsync(async serviceProvider =>
            {
                var service = serviceProvider.GetRequiredService<IDividendService>();
                await service.DeleteAsync(dividendId);
            });

            var listAfterDelete = await ExecuteScopeAsync(async serviceProvider =>
            {
                var service = serviceProvider.GetRequiredService<IDividendService>();
                return await service.GetAllAsync(new DividendFilterDto
                {
                    SecurityId = securityId,
                    PageIndex = 1,
                    RecordsQuantity = 10
                });
            });

            Assert.DoesNotContain(listAfterDelete.Items, item => item.Id == dividendId);
        }

        [Fact]
        public async Task GetAvailableAsync_ReturnsQuantityAtEachUtcSnapshotAfterFullSale()
        {
            var cancellationToken = TestContext.Current.CancellationToken;
            var securityId = await SetupSecurity();
            var brokerAccountId = Assert.Single(await CreateBrokerAccountsAsync("Closed position"));
            var firstSnapshot = new DateOnly(2024, 6, 10);
            var secondSnapshot = firstSnapshot.AddDays(1);
            var firstDividendId = await CreateDividendAsync(securityId, firstSnapshot);
            var secondDividendId = await CreateDividendAsync(securityId, secondSnapshot);

            await using (var databaseContext = CreateDbContext())
            {
                databaseContext.AddRange(
                    CreateTrade(brokerAccountId, securityId, new DateTime(2024, 6, 10, 23, 59, 59, DateTimeKind.Utc), 10),
                    CreateTrade(brokerAccountId, securityId, secondSnapshot.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc), 5),
                    CreateTrade(brokerAccountId, securityId, secondSnapshot.ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc), 3, isSell: true),
                    CreateTrade(brokerAccountId, securityId, secondSnapshot.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc), 12, isSell: true));
                await databaseContext.SaveChangesAsync(cancellationToken);
            }

            var available = await ExecuteScopeAsync(async serviceProvider =>
            {
                var databaseContext = serviceProvider.GetRequiredService<ApplicationDbContext>();
                await using var databaseTransaction = await databaseContext.Database.BeginTransactionAsync(cancellationToken);
                await databaseContext.Database.ExecuteSqlRawAsync("SET LOCAL TIME ZONE 'Pacific/Auckland'", cancellationToken);
                var service = serviceProvider.GetRequiredService<IDividendService>();
                return (await service.GetAvailableAsync(brokerAccountId)).ToDictionary(dividend => dividend.Dividend.Id);
            });

            Assert.Equal(2, available.Count);
            Assert.Equal(10, available[firstDividendId].QuantityAtSnapshot);
            Assert.Equal(12, available[secondDividendId].QuantityAtSnapshot);
            var dividend = available[firstDividendId].Dividend;
            Assert.Equal(firstSnapshot, dividend.SnapshotDate);
            Assert.Equal(firstSnapshot.AddDays(-1), dividend.DeclarationDate);
            Assert.Equal(2.5m, dividend.Amount);
            Assert.Equal(securityId, dividend.SecurityId);
            Assert.Equal(securityId, dividend.Security.Id);
            Assert.NotNull(dividend.Security.Currency);
            Assert.Equal(CurrencyConstants.USD, dividend.Security.Currency.Id);
        }

        [Theory]
        [InlineData(1, null)]
        [InlineData(-2, -1)]
        [InlineData(-2, 0)]
        [InlineData(null, null)]
        public async Task GetAvailableAsync_ExcludesDividendsWithoutPositivePosition(int? purchaseDayOffset, int? saleDayOffset)
        {
            var securityId = await SetupSecurity();
            var brokerAccountId = Assert.Single(await CreateBrokerAccountsAsync("Ineligible position"));
            var snapshotDate = new DateOnly(2024, 6, 10);
            await CreateDividendAsync(securityId, snapshotDate);

            await using (var databaseContext = CreateDbContext())
            {
                if (purchaseDayOffset.HasValue)
                {
                    var purchaseDate = snapshotDate.AddDays(purchaseDayOffset.Value).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
                    databaseContext.Add(CreateTrade(brokerAccountId, securityId, purchaseDate, 10));
                }

                if (saleDayOffset.HasValue)
                {
                    var saleDate = snapshotDate.AddDays(saleDayOffset.Value).ToDateTime(new TimeOnly(23, 59, 59), DateTimeKind.Utc);
                    databaseContext.Add(CreateTrade(brokerAccountId, securityId, saleDate, 10, isSell: true));
                }

                await databaseContext.SaveChangesAsync(TestContext.Current.CancellationToken);
            }

            Assert.Empty(await GetAvailableDividendsAsync(brokerAccountId));
        }

        [Fact]
        public async Task GetAvailableAsync_IsolatesTransactionsAndPaymentsByAccount()
        {
            var cancellationToken = TestContext.Current.CancellationToken;
            var securityId = await SetupSecurity();
            var otherSecurityId = await SetupSecurity();
            var brokerAccountIds = await CreateBrokerAccountsAsync("Paid account", "Unpaid account", "Other security account");
            var paidAccountId = brokerAccountIds[0];
            var unpaidAccountId = brokerAccountIds[1];
            var otherSecurityAccountId = brokerAccountIds[2];
            var snapshotDate = new DateOnly(2024, 6, 10);
            var dividendId = await CreateDividendAsync(securityId, snapshotDate);
            var tradeDate = snapshotDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

            await using var databaseContext = CreateDbContext();
            databaseContext.AddRange(
                CreateTrade(paidAccountId, securityId, tradeDate, 12),
                CreateTrade(unpaidAccountId, securityId, tradeDate, 4),
                CreateTrade(unpaidAccountId, otherSecurityId, tradeDate, 50),
                CreateTrade(otherSecurityAccountId, otherSecurityId, tradeDate, 20));
            await databaseContext.SaveChangesAsync(cancellationToken);

            var unpaidDividend = Assert.Single(await GetAvailableDividendsAsync(paidAccountId));
            Assert.Equal(dividendId, unpaidDividend.Dividend.Id);
            Assert.Equal(12, unpaidDividend.QuantityAtSnapshot);

            databaseContext.Add(new DividendPayment
            {
                Id = Guid.NewGuid(),
                DividendId = dividendId,
                BrokerAccountId = paidAccountId,
                SecuritiesQuantity = 12,
                ReceivedAt = snapshotDate.AddDays(1)
            });
            await databaseContext.SaveChangesAsync(cancellationToken);

            Assert.Empty(await GetAvailableDividendsAsync(paidAccountId));
            Assert.Empty(await GetAvailableDividendsAsync(otherSecurityAccountId));
            var availableDividend = Assert.Single(await GetAvailableDividendsAsync(unpaidAccountId));
            Assert.Equal(dividendId, availableDividend.Dividend.Id);
            Assert.Equal(4, availableDividend.QuantityAtSnapshot);
        }

        private Task<IEnumerable<AvailableDividendDto>> GetAvailableDividendsAsync(Guid brokerAccountId)
        {
            return ExecuteScopeAsync(serviceProvider =>
                serviceProvider.GetRequiredService<IDividendService>().GetAvailableAsync(brokerAccountId));
        }

        private Task<Guid> CreateDividendAsync(Guid securityId, DateOnly snapshotDate)
        {
            return ExecuteScopeAsync(serviceProvider =>
                serviceProvider.GetRequiredService<IDividendService>().AddAsync(new DividendDto
                {
                    SecurityId = securityId,
                    Amount = 2.5m,
                    DeclarationDate = snapshotDate.AddDays(-1),
                    SnapshotDate = snapshotDate
                }));
        }

        private async Task<Guid[]> CreateBrokerAccountsAsync(params string[] accountNames)
        {
            await using var databaseContext = CreateDbContext();
            var broker = new Broker { Id = Guid.NewGuid(), Name = "Dividend broker" };
            var accountType = new BrokerAccountType { Id = Guid.NewGuid(), Name = "Dividend account type" };
            var accounts = accountNames.Select(accountName => new BrokerAccount
            {
                Id = Guid.NewGuid(),
                Name = accountName,
                Broker = broker,
                Type = accountType,
                CurrencyId = CurrencyConstants.USD
            }).ToArray();

            databaseContext.AddRange(accounts);
            await databaseContext.SaveChangesAsync(TestContext.Current.CancellationToken);
            return accounts.Select(account => account.Id).ToArray();
        }

        private static SecurityTransaction CreateTrade(Guid brokerAccountId, Guid securityId, DateTime date, int quantity, bool isSell = false)
        {
            return new SecurityTransaction
            {
                Id = Guid.NewGuid(),
                BrokerAccountId = brokerAccountId,
                SecurityId = securityId,
                Date = date,
                Quantity = quantity,
                Price = 100m,
                IsSell = isSell
            };
        }

        private async Task<Guid> SetupSecurity()
        {
            var securityTypeId = await ExecuteScopeAsync(async serviceProvider =>
            {
                var service = serviceProvider.GetRequiredService<ISecurityTypeService>();
                return await service.AddAsync(new SecurityTypeDto { Name = "Dividend Stock Type" });
            });

            return await ExecuteScopeAsync(async serviceProvider =>
            {
                var service = serviceProvider.GetRequiredService<ISecurityService>();
                var securityResult = await service.AddAsync(new SecurityDto
                {
                    Name = "Dividend Payer Inc",
                    Ticker = $"DIV-{Guid.NewGuid():N}",
                    TypeId = securityTypeId,
                    CurrencyId = CurrencyConstants.USD,
                    ActualPrice = 100m
                }, null);
                return securityResult.Data!.Id;
            });
        }
    }
}
