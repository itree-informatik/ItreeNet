using ItreeNet.Data.Models;

namespace ItreeNet.Data.Extensions
{
    public static class Globals
    {
        public static List<string> BossList = new();
        public static string? FileStorePath { get; set; }

        /// <summary>
        ///     Tagesarbeitszeiten aus der Config-Sektion "Tagesarbeitszeit", aufsteigend nach GueltigAb.
        ///     Wird beim Start über <see cref="SetTagesarbeitszeiten" /> gesetzt und geprüft.
        /// </summary>
        public static IReadOnlyList<TagesarbeitszeitEintrag> Tagesarbeitszeiten { get; private set; } = [];

        public static void SetTagesarbeitszeiten(List<TagesarbeitszeitEintrag>? eintraege)
        {
            if (eintraege == null || eintraege.Count == 0)
            {
                throw new InvalidDataException("No Tagesarbeitszeit in configuration found!");
            }

            foreach (var eintrag in eintraege)
            {
                if (eintrag.GueltigAb.Day != 1)
                {
                    throw new InvalidDataException($"Tagesarbeitszeit: GueltigAb {eintrag.GueltigAb:yyyy-MM-dd} muss ein Monatserster sein");
                }

                if (eintrag.Stunden <= 0 || eintrag.Stunden > 24)
                {
                    throw new InvalidDataException($"Tagesarbeitszeit ab {eintrag.GueltigAb:yyyy-MM-dd}: Stunden {eintrag.Stunden} ungültig");
                }
            }

            var doppelt = eintraege.GroupBy(e => e.GueltigAb).FirstOrDefault(g => g.Count() > 1);
            if (doppelt != null)
            {
                throw new InvalidDataException($"Tagesarbeitszeit: GueltigAb {doppelt.Key:yyyy-MM-dd} ist mehrfach eingetragen");
            }

            Tagesarbeitszeiten = eintraege.OrderBy(e => e.GueltigAb).ToList();
        }

        /// <summary>
        ///     Stunden pro Arbeitstag bei 100 % Pensum, die am angegebenen Datum gelten.
        /// </summary>
        public static decimal GetTagesarbeitszeit(DateOnly datum)
        {
            return Tagesarbeitszeiten.LastOrDefault(e => e.GueltigAb <= datum)?.Stunden
                   ?? throw new InvalidDataException($"Keine Tagesarbeitszeit für {datum:dd.MM.yyyy} konfiguriert");
        }
    }
}
