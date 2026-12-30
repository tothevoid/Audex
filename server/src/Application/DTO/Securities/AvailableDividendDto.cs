namespace Audex.Application.DTO.Securities
{
    public sealed record AvailableDividendDto(DividendDto Dividend, int QuantityAtSnapshot);
}
