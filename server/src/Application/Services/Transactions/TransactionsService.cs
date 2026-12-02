using Audex.Application.DTO.Transactions;
using Audex.Application.Interfaces.Currencies;
using Audex.Application.Interfaces.Transactions;
using Audex.Application.Mappings;
using Audex.Infrastructure.Entities.Transactions;
using Audex.Infrastructure.Interfaces.Database;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Audex.Infrastructure.Entities.Accounts;

namespace Audex.Application.Services.Transactions
{
    public class TransactionsService: ITransactionsService
    {
        private readonly IUnitOfWork _db;
        private readonly IRepository<Transaction> _transactionsRepo;
        private readonly IRepository<Account> _accountRepo;
        private readonly ApplicationMapper _mapper;
        private readonly ICurrencyRateResolutionService _currencyRateResolutionService;

        public TransactionsService(
            IUnitOfWork uow,
            ApplicationMapper mapper,
            ICurrencyRateResolutionService currencyRateResolutionService)
        {
            _db = uow;
            _mapper = mapper;
            _currencyRateResolutionService = currencyRateResolutionService;
            _transactionsRepo = uow.CreateRepository<Transaction>();
            _accountRepo = uow.CreateRepository<Account>();
        }

        public async Task<TransactionDto> GetByIdAsync(Guid id)
        {
            var transaction =  await _transactionsRepo.GetByIdAsync(id);
            return _mapper.Map(transaction);
        }

        public async Task<DateOnly?> GetEarliestDateAsync()
        {
            var earliest = await _transactionsRepo.GetMinAsync(transaction => transaction.Date);
            return earliest?.Date;
        }

        public async Task<IEnumerable<TransactionDto>> GetAllAsync(TransactionFilterDto filter)
        {
            var (startDate, endDate) = GetDateRange(filter.Month, filter.Year);

            var transactions = (await _transactionsRepo.GetAllAsync(
                transaction => transaction.Date >= startDate
                    && transaction.Date <= endDate
                    && (filter.ShowSystem || !transaction.IsSystem),
                GetFullHierarchyColumns))
                .OrderByDescending(transaction => transaction.Date)
                .ToList();

            var ratesByKey = await ResolveRatesForTransactionsAsync(transactions);

            var transactionDtos = _mapper.Map(transactions).ToList();
            foreach (var transactionDto in transactionDtos)
            {
                var currencyId = transactionDto.Account?.CurrencyId ?? Guid.Empty;
                var rate = ResolveTransactionRate(currencyId, transactionDto.Date, ratesByKey);

                transactionDto.ConvertedAmount = rate.HasValue
                    ? Math.Round(transactionDto.Amount * rate.Value, 2, MidpointRounding.AwayFromZero)
                    : null;
                transactionDto.ConvertedCashback = rate.HasValue
                    ? Math.Round(transactionDto.Cashback * rate.Value, 2, MidpointRounding.AwayFromZero)
                    : null;
            }

            return transactionDtos;
        }

        public async Task<TransactionSummaryDto> GetSummaryAsync(TransactionFilterDto filter)
        {
            var (startDate, endDate) = GetDateRange(filter.Month, filter.Year);

            var transactions = (await _transactionsRepo.GetAllAsync(
                transaction => transaction.Date >= startDate
                    && transaction.Date <= endDate
                    && (filter.ShowSystem || !transaction.IsSystem),
                GetFullHierarchyColumns))
                .ToList();

            var ratesByKey = await ResolveRatesForTransactionsAsync(transactions);

            decimal totalIncome = 0;
            decimal totalExpenses = 0;
            decimal totalCashback = 0;

            foreach (var transaction in transactions)
            {
                var currencyId = transaction.Account?.CurrencyId ?? Guid.Empty;
                var currencyRate = ResolveTransactionRate(currencyId, transaction.Date, ratesByKey);
                if (!currencyRate.HasValue)
                {
                    continue;
                }

                var convertedAmount = transaction.Amount * currencyRate.Value;
                var convertedCashback = transaction.Cashback * currencyRate.Value;

                if (transaction.Amount > 0)
                {
                    totalIncome += convertedAmount;
                }
                else
                {
                    totalExpenses += Math.Abs(convertedAmount);
                }

                totalCashback += convertedCashback;
            }

            var netExpenses = totalExpenses - totalCashback;
            var netBalance = totalIncome - netExpenses;

            var daysInPeriod = endDate.DayNumber - startDate.DayNumber + 1;
            var dailyAverageExpense = daysInPeriod > 0 ? netExpenses / daysInPeriod : 0;

            return new TransactionSummaryDto
            {
                TotalIncome = totalIncome,
                TotalExpenses = totalExpenses,
                TotalCashback = totalCashback,
                NetExpenses = netExpenses,
                NetBalance = netBalance,
                DailyAverageExpense = dailyAverageExpense
            };
        }

        private async Task<IReadOnlyDictionary<(Guid CurrencyId, DateOnly Date), decimal>> ResolveRatesForTransactionsAsync(
            IReadOnlyCollection<Transaction> transactions)
        {
            var currencyIds = transactions
                .Where(transaction => transaction.Account?.CurrencyId != null && transaction.Account.CurrencyId != Guid.Empty)
                .Select(transaction => transaction.Account.CurrencyId)
                .Distinct()
                .ToList();

            var dates = transactions
                .Select(transaction => transaction.Date)
                .Distinct()
                .ToList();

            if (currencyIds.Count == 0 || dates.Count == 0)
            {
                return new Dictionary<(Guid CurrencyId, DateOnly Date), decimal>();
            }

            return await _currencyRateResolutionService.GetCurrenciesHistoriesAsync(currencyIds, dates);
        }

        private static decimal? ResolveTransactionRate(
            Guid currencyId,
            DateOnly date,
            IReadOnlyDictionary<(Guid CurrencyId, DateOnly Date), decimal> ratesByKey)
        {
            if (currencyId != Guid.Empty && ratesByKey.TryGetValue((currencyId, date), out var historicalRate))
            {
                return historicalRate;
            }

            return null;
        }

        public async Task<TransactionDto> AddAsync(TransactionRequestDto transactionRequestDto)
        {
            var transaction = _mapper.Map(transactionRequestDto);
            transaction.Id = Guid.NewGuid();
            var sourceId = transactionRequestDto.AccountId;
            if (sourceId != default)
            {
                transaction.AccountId = sourceId;

                var account = await _accountRepo.GetByIdAsync(sourceId);
                account.Balance += transaction.Amount;
                _accountRepo.Update(account);
            }

            await _transactionsRepo.AddAsync(transaction);
            await _db.CommitAsync();

            var newTransaction = await _transactionsRepo.GetByIdAsync(transaction.Id, GetFullHierarchyColumns, true);
            return _mapper.Map(newTransaction);
        }

        public async Task UpdateAsync(TransactionRequestDto transactionToUpdate)
        {
            var transaction = _mapper.Map(transactionToUpdate);
            var sourceId = transactionToUpdate.AccountId;
            if (sourceId != default)
            {
                transaction.AccountId = sourceId;
            }

            var lastTransaction = await _transactionsRepo.GetByIdAsync(transactionToUpdate.Id);
            var lastTransactionDto = _mapper.Map(lastTransaction);
            _transactionsRepo.Update(transaction);

            await RecalculateAccount(lastTransactionDto, transactionToUpdate);
            await _db.CommitAsync();
        }

        private async Task RecalculateAccount(TransactionDto currentTransaction, TransactionRequestDto updatedTransaction)
        {
            var accountsToUpdate = new List<(Guid accountId, decimal delta)>();
            var lastTransactionId = currentTransaction.AccountId != Guid.Empty ? currentTransaction.AccountId : (currentTransaction?.Account?.Id ?? default);
            var updateAccountModelId = updatedTransaction.AccountId;

            //account deleted from transaction
            if (lastTransactionId != default && updateAccountModelId == default)
            {
                var difference = currentTransaction.Amount * -1;
                accountsToUpdate.Add((lastTransactionId, difference));
            }
            //account added to transaction
            else if (lastTransactionId == default && updateAccountModelId != default)
            {
                accountsToUpdate.Add((updateAccountModelId,updatedTransaction.Amount));
            }
            //changed account from transaction
            else if (lastTransactionId != default && updateAccountModelId != default &&
                lastTransactionId != updateAccountModelId)
            {
                accountsToUpdate.Add((lastTransactionId, currentTransaction.Amount * -1));
                accountsToUpdate.Add((updateAccountModelId, updatedTransaction.Amount));
            }
            //changed money quantity of the same account
            else if (lastTransactionId != default && updateAccountModelId != default &&
                currentTransaction.Amount != updatedTransaction.Amount)
            {
                var difference = updatedTransaction.Amount - currentTransaction.Amount;
                accountsToUpdate.Add((updateAccountModelId, difference));
            }

            foreach (var account in accountsToUpdate)
            {
                var accountEntity = await _accountRepo.GetByIdAsync(account.accountId);
                accountEntity.Balance += account.delta;
                _accountRepo.Update(accountEntity);
            }
        }

        public async Task DeleteAsync(Guid id)
        {
            var transaction = await _transactionsRepo.GetByIdAsync(id);

            if (transaction == null)
            {
                throw new ArgumentException(nameof(id));
            }

            var sourceId = transaction.AccountId != Guid.Empty ? transaction.AccountId : (transaction?.Account?.Id ?? default);
            if (sourceId != default && transaction.Amount != 0)
            {
                var accountEntity = await _accountRepo.GetByIdAsync(sourceId);
                accountEntity.Balance += transaction.Amount * -1;
                _accountRepo.Update(accountEntity);

            }

            await _transactionsRepo.DeleteAsync(transaction.Id);
            await _db.CommitAsync();
        }

        private (DateOnly, DateOnly) GetDateRange(int? month, int year)
        {
            if (month.HasValue && month.Value is >= 1 and <= 12)
            {
                var startDate = new DateOnly(year, month.Value, 1);
                var endDate = startDate.AddMonths(1).AddDays(-1);
                return (startDate, endDate);
            }

            return (new DateOnly(year, 1, 1), new DateOnly(year, 12, 31));
        }

        private IQueryable<Transaction> GetFullHierarchyColumns(
            IQueryable<Transaction> transactionQuery)
        {
            return transactionQuery
                .Include(transaction => transaction.TransactionType)
                .Include(transaction => transaction.Account.Currency)
                .Include(transaction => transaction.Account.AccountType)
                .Include(transaction => transaction.Account.Bank);
        }
    }
}