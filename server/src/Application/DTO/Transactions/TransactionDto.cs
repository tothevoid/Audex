using Audex.Application.DTO.Accounts;

namespace Audex.Application.DTO.Transactions
{
    public class TransactionDto : TransactionRequestDto
    {
        public AccountDto Account { get; set; }

        public TransactionTypeDto TransactionType { get; set; }

        public decimal? ConvertedAmount { get; set; }

        public decimal? ConvertedCashback { get; set; }
    }
}
