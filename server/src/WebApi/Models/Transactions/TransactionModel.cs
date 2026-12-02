using Audex.WebApi.Models.Accounts;

namespace Audex.WebApi.Models.Transactions
{
    public class TransactionModel : TransactionRequestModel
    {
        public AccountModel Account { get; set; }

        public TransactionTypeModel TransactionType { get; set; }

        public decimal? ConvertedAmount { get; set; }

        public decimal? ConvertedCashback { get; set; }
    }
}