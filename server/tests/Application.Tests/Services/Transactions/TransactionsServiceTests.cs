using Microsoft.Extensions.DependencyInjection;
using Audex.Application.DTO.Accounts;
using Audex.Application.DTO.Common;
using Audex.Application.DTO.Transactions;
using Audex.Application.Interfaces.Accounts;
using Audex.Application.Interfaces.Currencies;
using Audex.Application.Interfaces.Transactions;
using Audex.Infrastructure.Constants;

namespace Audex.Application.Tests.Services.Transactions
{
    public class TransactionsServiceTests : TestBase
    {
        public TransactionsServiceTests(ServiceProviderFixture serviceProviderFixture) : base(serviceProviderFixture)
        {
        }

        [Fact]
        public async Task TestAddAndGetById()
        {
            var (accountId, typeId) = await SetupDependencies();

            var transactionRequestDto = new TransactionRequestDto
            {
                Amount = 150m,
                Date = DateOnly.FromDateTime(DateTime.UtcNow),
                Name = "Groceries",
                AccountId = accountId,
                TransactionTypeId = typeId
            };

            var created = await ExecuteScopeAsync(async sp =>
            {
                var service = sp.GetRequiredService<ITransactionsService>();
                return await service.AddAsync(transactionRequestDto);
            });

            Assert.NotNull(created);
            Assert.NotEqual(Guid.Empty, created.Id);
            Assert.Equal("Groceries", created.Name);
            Assert.Equal(150m, created.Amount);

            var fetched = await ExecuteScopeAsync(async sp =>
            {
                var service = sp.GetRequiredService<ITransactionsService>();
                return await service.GetByIdAsync(created.Id);
            });

            Assert.NotNull(fetched);
            Assert.Equal(created.Id, fetched.Id);

            // Verify account balance was updated
            var accountBalance = await ExecuteScopeAsync(async sp =>
            {
                var accService = sp.GetRequiredService<IAccountService>();
                var acc = await accService.GetByIdAsync(accountId);
                return acc.Balance;
            });

            Assert.Equal(1150m, accountBalance); // Initial 1000 + 150
        }

        [Fact]
        public async Task TestGetAll_FiltersByMonthYearAndSystem()
        {
            var (accountId, typeId) = await SetupDependencies();
            var now = DateTime.UtcNow;

            await ExecuteScopeAsync(async sp =>
            {
                var service = sp.GetRequiredService<ITransactionsService>();
                await service.AddAsync(new TransactionRequestDto
                {
                    Amount = 50m,
                    Date = DateOnly.FromDateTime(now),
                    Name = "Regular Tx",
                    AccountId = accountId,
                    TransactionTypeId = typeId
                });
            });

            var allRegular = await ExecuteScopeAsync(async sp =>
            {
                var service = sp.GetRequiredService<ITransactionsService>();
                return await service.GetAllAsync(new TransactionFilterDto
                {
                    Month = now.Month,
                    Year = now.Year,
                    ShowSystem = false
                });
            });

            Assert.NotNull(allRegular);
            Assert.Contains(allRegular, transaction => transaction.Name == "Regular Tx");

            var allYear = await ExecuteScopeAsync(async sp =>
            {
                var service = sp.GetRequiredService<ITransactionsService>();
                return await service.GetAllAsync(new TransactionFilterDto
                {
                    Month = null,
                    Year = now.Year,
                    ShowSystem = false
                });
            });

            Assert.NotNull(allYear);
            Assert.Contains(allYear, transaction => transaction.Name == "Regular Tx");
        }

        [Fact]
        public async Task TestUpdate_RecalculatesAccountBalance()
        {
            var (accountId, typeId) = await SetupDependencies();

            var created = await ExecuteScopeAsync(async sp =>
            {
                var service = sp.GetRequiredService<ITransactionsService>();
                return await service.AddAsync(new TransactionRequestDto
                {
                    Amount = 200m,
                    Date = DateOnly.FromDateTime(DateTime.UtcNow),
                    Name = "Initial Tx",
                    AccountId = accountId,
                    TransactionTypeId = typeId
                });
            });

            var updateRequest = new TransactionRequestDto
            {
                Id = created.Id,
                Amount = 500m,
                Name = "Updated Tx Amount",
                Date = created.Date,
                AccountId = created.AccountId,
                TransactionTypeId = created.TransactionTypeId,
                Cashback = created.Cashback,
                IsSystem = created.IsSystem
            };

            await ExecuteScopeAsync(async sp =>
            {
                var service = sp.GetRequiredService<ITransactionsService>();
                await service.UpdateAsync(updateRequest);
            });

            var accountBalance = await ExecuteScopeAsync(async sp =>
            {
                var accService = sp.GetRequiredService<IAccountService>();
                var acc = await accService.GetByIdAsync(accountId);
                return acc.Balance;
            });

            // Initial 1000 + 500
            Assert.Equal(1500m, accountBalance);
        }

        [Fact]
        public async Task TestDelete_RevertsAccountBalance()
        {
            var (accountId, typeId) = await SetupDependencies();

            var created = await ExecuteScopeAsync(async sp =>
            {
                var service = sp.GetRequiredService<ITransactionsService>();
                return await service.AddAsync(new TransactionRequestDto
                {
                    Amount = 300m,
                    Date = DateOnly.FromDateTime(DateTime.UtcNow),
                    Name = "Tx To Delete",
                    AccountId = accountId,
                    TransactionTypeId = typeId
                });
            });

            await ExecuteScopeAsync(async sp =>
            {
                var service = sp.GetRequiredService<ITransactionsService>();
                await service.DeleteAsync(created.Id);
            });

            var accountBalance = await ExecuteScopeAsync(async sp =>
            {
                var accService = sp.GetRequiredService<IAccountService>();
                var acc = await accService.GetByIdAsync(accountId);
                return acc.Balance;
            });

            // 1000 initial + 300 - 300 = 1000
            Assert.Equal(1000m, accountBalance);
        }

        [Fact]
        public async Task TestGetAllAndSummary_UsesHistoricalCurrencyRates()
        {
            var (accountId, typeId) = await SetupDependencies();
            var transactionDate = new DateOnly(2024, 5, 11);

            await ExecuteScopeAsync(async serviceProvider =>
            {
                var historyService = serviceProvider.GetRequiredService<ICurrencyHistoryService>();
                await historyService.UpsertRatesAsync(
                    CurrencyConstants.USD,
                    [
                        new DateValueDto { Date = new DateOnly(2024, 5, 10), Value = 92m },
                        new DateValueDto { Date = new DateOnly(2024, 5, 13), Value = 92m }
                    ]);

                var service = serviceProvider.GetRequiredService<ITransactionsService>();
                await service.AddAsync(new TransactionRequestDto
                {
                    Amount = -10m,
                    Cashback = 1m,
                    Date = transactionDate,
                    Name = "Historical FX Tx",
                    AccountId = accountId,
                    TransactionTypeId = typeId
                });
            });

            var transactions = await ExecuteScopeAsync(async serviceProvider =>
            {
                var service = serviceProvider.GetRequiredService<ITransactionsService>();
                return await service.GetAllAsync(new TransactionFilterDto
                {
                    Month = 5,
                    Year = 2024,
                    ShowSystem = false
                });
            });

            var historicalTransaction = Assert.Single(transactions, transaction => transaction.Name == "Historical FX Tx");
            Assert.Equal(-920m, historicalTransaction.ConvertedAmount);
            Assert.Equal(92m, historicalTransaction.ConvertedCashback);

            var summary = await ExecuteScopeAsync(async serviceProvider =>
            {
                var service = serviceProvider.GetRequiredService<ITransactionsService>();
                return await service.GetSummaryAsync(new TransactionFilterDto
                {
                    Month = 5,
                    Year = 2024,
                    ShowSystem = false
                });
            });

            Assert.Equal(920m, summary.TotalExpenses);
            Assert.Equal(92m, summary.TotalCashback);
        }

        private async Task<(Guid accountId, Guid typeId)> SetupDependencies()
        {
            var accountId = await ExecuteScopeAsync(async sp =>
            {
                var accService = sp.GetRequiredService<IAccountService>();
                return await accService.AddAsync(new AccountDto
                {
                    Active = true,
                    Name = "Tx Test Account",
                    AccountTypeId = AccountTypeConstants.Cash,
                    CurrencyId = CurrencyConstants.USD,
                    Balance = 1000m,
                    CreatedOn = DateOnly.FromDateTime(DateTime.UtcNow)
                });
            });

            var typeId = await ExecuteScopeAsync(async sp =>
            {
                var typeService = sp.GetRequiredService<ITransactionTypeService>();
                var added = await typeService.AddAsync(new TransactionTypeDto { Active = true, Name = "Tx Category" }, null);
                return added.Id;
            });

            return (accountId, typeId);
        }
    }
}
