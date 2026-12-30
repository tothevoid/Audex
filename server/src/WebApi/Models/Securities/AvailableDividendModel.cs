namespace Audex.WebApi.Models.Securities
{
    public sealed class AvailableDividendModel
    {
        public required DividendModel Dividend { get; init; }
        public required int QuantityAtSnapshot { get; init; }
    }
}
