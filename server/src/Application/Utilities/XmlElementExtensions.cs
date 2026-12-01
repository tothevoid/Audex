#nullable enable
using System;
using System.Globalization;
using System.Xml.Linq;

namespace Audex.Application.Utilities
{
    public static class XmlElementExtensions
    {
        public static string? GetElementValue(this XElement element, string name) =>
            element.Element(name)?.Value.Trim();

        public static string? GetAttributeValue(this XElement element, string name) =>
            element.Attribute(name)?.Value.Trim();

        public static DateOnly? GetAttributeDateOnly(this XElement element, string name, string format = "dd.MM.yyyy")
        {
            var text = element.GetAttributeValue(name);
            return DateOnly.TryParseExact(text, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var value)
                ? value
                : null;
        }

        public static decimal? GetElementDecimal(this XElement element, string name)
        {
            var text = element.GetElementValue(name)?.Replace(',', '.');
            return decimal.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out var value)
                ? value
                : null;
        }
    }
}
