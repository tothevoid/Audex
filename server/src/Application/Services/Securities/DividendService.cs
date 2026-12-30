using Microsoft.EntityFrameworkCore;
using Audex.Application.DTO.Securities;
using Audex.Application.Interfaces.Securities;
using Audex.Application.Mappings;
using Audex.Infrastructure.Entities.Securities;
using Audex.Infrastructure.Interfaces.Database;
using Audex.Infrastructure.Queries;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Audex.Shared.Common;

namespace Audex.Application.Services.Securities
{
    public class DividendService : IDividendService
    {
        private readonly IUnitOfWork _db;

        private readonly IRepository<Dividend> _dividendRepo;
        private readonly ApplicationMapper _mapper;
        public DividendService(IUnitOfWork unitOfWork, ApplicationMapper mapper)
        {
            _db = unitOfWork;
            _mapper = mapper;
            _dividendRepo = unitOfWork.CreateRepository<Dividend>();
        }

        public async Task<PagedResult<DividendDto>> GetAllAsync(DividendFilterDto filter)
        {
            var query = new ComplexQueryBuilder<Dividend>()
                .AddPagination(filter, dividend => dividend.SnapshotDate, true)
                .AddFilter(dividend => dividend.SecurityId == filter.SecurityId)
                .AddJoins(GetFullHierarchyColumns)
                .GetQuery();

            var pagedDividends = await _dividendRepo.GetPagedAsync(query);
            return _mapper.Map(pagedDividends);
        }

        public async Task<IEnumerable<AvailableDividendDto>> GetAvailableAsync(Guid brokerAccountId)
        {
            var dividends = await _dividendRepo.GetProjectedAsync(dividendQuery => GetFullHierarchyColumns(dividendQuery)
                .Where(dividend => !dividend.DividendPayments.Any(payment => payment.BrokerAccountId == brokerAccountId))
                .Select(dividend => new
                {
                    Dividend = dividend,
                    QuantityAtSnapshot = dividend.Security.SecurityTransactions
                        // Npgsql converts a timestamptz to its UTC date for DateOnly.FromDateTime.
                        .Where(transaction => transaction.BrokerAccountId == brokerAccountId &&
                            DateOnly.FromDateTime(transaction.Date) <= dividend.SnapshotDate)
                        .Sum(transaction => transaction.IsSell ? -transaction.Quantity : transaction.Quantity)
                })
                .Where(dividend => dividend.QuantityAtSnapshot > 0));

            return dividends.Select(dividend => new AvailableDividendDto(
                _mapper.Map(dividend.Dividend), dividend.QuantityAtSnapshot));
        }

        public async Task UpdateAsync(DividendDto securityTypeDto)
        {
            var dividend = _mapper.Map(securityTypeDto);
            _dividendRepo.Update(dividend);
            await _db.CommitAsync();
        }

        public async Task<Guid> AddAsync(DividendDto securityDto)
        {
            var dividend = _mapper.Map(securityDto);
            dividend.Id = Guid.NewGuid();
            await _dividendRepo.AddAsync(dividend);
            await _db.CommitAsync();
            return dividend.Id;
        }

        public async Task DeleteAsync(Guid id)
        {
            await _dividendRepo.DeleteAsync(id);
            await _db.CommitAsync();
        }

        private IQueryable<Dividend> GetFullHierarchyColumns(IQueryable<Dividend> dividendQuery)
        {
            return dividendQuery.Include(dividend => dividend.Security.Currency);
        }
    }
}
