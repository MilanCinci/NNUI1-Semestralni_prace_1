using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NNUI1_Semestralni_prace_1.Models
{
    /// <summary>
    /// Třída slouží k definování jednotlivých vyhledávacích algoritmů
    /// </summary>
    public static class Algoritmy
    {
        /// <summary>
        /// Slovník všech dostupných vyhledávacích algoritmů
        /// </summary>
        public static Dictionary<TypAlgoritmu, string> DostupneAlgoritmy { get; private set; } = new Dictionary<TypAlgoritmu, string>();

        /// <summary>
        /// Statický konstruktor pro inicializaci slovníku algoritmů
        /// </summary>
        static Algoritmy()
        {
            DostupneAlgoritmy.Add(TypAlgoritmu.AStar, "A*");
            DostupneAlgoritmy.Add(TypAlgoritmu.BIDI, "BIDI");
        }
    }
}
