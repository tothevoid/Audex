using System;
using Audex.Shared.Entities;

namespace Audex.Application.DTO.Transactions
{
    public class TransactionRequestDto : BaseEntity
    {
        public string Name { get; set; }

        public DateOnly Date { get; set; }

        public decimal Amount { get; set; }

        public decimal Cashback { get; set; }

        public bool IsSystem { get; set; }

        public Guid AccountId { get; set; }

        public Guid TransactionTypeId { get; set; }
    }
}
