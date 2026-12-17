using System.Globalization;
using MudBlazor;
using MudBlazor.Utilities.Exceptions;

namespace ItreeNet.Data.Extensions
{
    /// <summary>
    ///     Converter für editierbare MudDatePicker: zeigt das Datum im Anzeigeformat an, akzeptiert bei der
    ///     Eingabe aber auch einstellige Tage/Monate, zwei- oder vierstellige Jahre, Eingaben ohne Jahr
    ///     (aktuelles Jahr) und Eingaben ohne Punkte (z. B. 200127). MudBlazors Standard-Converter verlangt
    ///     exakt das DateFormat. Verwendung: <c>Converter="@FlexibleDateConverter.Standard"</c>.
    /// </summary>
    public class FlexibleDateConverter : IReversibleConverter<DateTime?, string?>
    {
        /// <summary>Anzeige dd.MM.yyyy (entspricht dem Standard der Kultur de-CH).</summary>
        public static readonly FlexibleDateConverter Standard = new("dd.MM.yyyy");

        private readonly string _anzeigeFormat;

        public FlexibleDateConverter(string anzeigeFormat)
        {
            _anzeigeFormat = anzeigeFormat;
        }

        private static readonly string[] EingabeFormate =
        [
            "d.M.yy", "d.M.yyyy", "d.M.", "d.M",
            "ddMMyy", "ddMMyyyy", "ddMM"
        ];

        private static readonly CultureInfo Kultur = CultureInfo.GetCultureInfo("de-CH");

        public string? Convert(DateTime? value) => value?.ToString(_anzeigeFormat, Kultur);

        public DateTime? ConvertBack(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            var text = value.Trim().Replace(',', '.').Replace('/', '.').Replace('-', '.');

            if (DateTime.TryParseExact(text, EingabeFormate, Kultur, DateTimeStyles.AllowWhiteSpaces, out var datum))
            {
                return datum.Date;
            }

            throw new ConversionException("Converter_InvalidDateTime", [], null!);
        }
    }
}
