using System;

namespace Audex.WebApi.Models.Common
{
    public class ChartPointModel
    {
        public DateOnly Date { get; set; }

        public decimal Value { get; set; }
    }
}
