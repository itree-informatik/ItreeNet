namespace ItreeNet.Data.Models
{
    /// <summary>
    ///     Eintrag der Config-Sektion "Tagesarbeitszeit": Stunden pro Arbeitstag bei 100 % Pensum,
    ///     gültig ab dem angegebenen Monatsersten bis zum nächsten Eintrag.
    /// </summary>
    public class TagesarbeitszeitEintrag
    {
        public DateOnly GueltigAb { get; set; }
        public decimal Stunden { get; set; }
    }
}
