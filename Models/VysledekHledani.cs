using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NNUI1_Semestralni_prace_1.Models
{
    /// <summary>
    /// Neměnný datový záznam (record) reprezentující kompletní výsledek běhu prohledávacího algoritmu v bludišti
    /// </summary>
    /// <param name="Cesta">Seznam postupných stavů agenta od startu do cíle</param>
    /// <param name="ProhledanePozice">Množina všech unikátních souřadnic [X, Y], které algoritmus během hledání expandoval</param>
    /// <param name="CelkovaCena">Celková cena nejlepší cesty v bodech</param>
    public record VysledekHledani(List<Agent>? Cesta, HashSet<(int x, int y)> ProhledanePozice, int CelkovaCena)
    {
        // <summary>
        /// Metoda zjišťuje, zda se podařilo nalézt platnou cestu do cíle
        /// </summary>
        public bool BylaCestaNalezena => Cesta != null && Cesta.Count > 0;
    }
}
