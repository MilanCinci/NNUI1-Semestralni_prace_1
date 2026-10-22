using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NNUI1_Semestralni_prace_1.Models
{
    /// <summary>
    /// Třída sloužící k výpočtu efektivního faktoru větvení (b*) daného algoritmu
    /// </summary>
    public static class EfektivniFaktorVetveni
    {
        /// <summary>
        /// Výchozí přesnost numerického řešení při metodě půlení intervalu
        /// </summary>
        private const double VychoziHodnotaTolerance = 1e-5;

        /// <summary>
        /// Mezní odchylka od hodnoty 1.0 pro bezpečné zabránění dělení nulou ve vzorci geometrické řady
        /// </summary>
        private const double MinHodnotaFaktoruVetveni = 1e-9;

        /// <summary>
        /// Výchozí maximální počet iterací zamezující uvíznutí výpočtu v nekonečném cyklu
        /// </summary>
        private const int VychoziMaxIteraci = 100;

        /// <summary>
        /// Metoda slouží k výpočtu efektivního faktoru větvení (b*) pomocí numerické metody půlenídolniHranice intervalu
        /// </summary>
        /// <param name="pocetUzlu">Celkový počet uzlů expandovaných algoritmem</param>
        /// <param name="hloubka">Hloubka nalezeného cíle</param>
        /// <param name="tolerance">Požadovaná přesnost numerického přiblížení výsledku</param>
        /// <param name="maxIteraci">Maximální počet povolených iterací</param>
        /// <returns>Vrací vypočtenou hodnotu efektivního faktoru větvení b*</returns>
        public static double Spocti(int pocetUzlu, int hloubka, double tolerance = VychoziHodnotaTolerance, int maxIteraci = VychoziMaxIteraci)
        {
            if (hloubka <= 0 || hloubka <= 0)
            {
                return 0.0;
            }

            // Pokud je cíl v hloubce 1, faktor větvení odpovídá přímo počtu expandovaných uzl
            if (hloubka == 1)
            {
                return (double)pocetUzlu;
            }

            // Spodní hranice faktoru větvení
            double dolniHranice = 1.0;

            // Hrubý horní odhad hranice
            double horniHranice = Math.Max(2.0, Math.Pow(pocetUzlu, 1.0 / hloubka) * 2.0);

            // Numerická metoda půlení intervalu
            for (int i = 0; i < maxIteraci; i++)
            {
                double stredIntervalu = (dolniHranice + horniHranice) / 2.0;

                // Spočtení teoretického počtu uzlů pro testovaný faktor větvení
                double hodnota = SpoctiSumu(stredIntervalu, hloubka);

                // Dosažení požadované přesnosti od skutečného počtu uzlů
                if (Math.Abs(hodnota - pocetUzlu) < tolerance)
                {
                    return stredIntervalu;
                }

                // Úprava mezí intervalu podle monotónnosti geometrické řady
                if (hodnota < pocetUzlu)
                {
                    dolniHranice = stredIntervalu;
                }

                else
                {
                    horniHranice = stredIntervalu;
                }
            }

            return (dolniHranice + horniHranice) / 2.0;
        }

        /// <summary>
        /// Metoda slouží k výpočtu součtu geometrické řady b + b^2 + ... + b^d
        /// </summary>
        /// <param name="faktorVetveni">Základ posloupnosti</param>
        /// <param name="hloubka">Hloubka stromu</param>
        /// <returns>Vrací teoretický počet vygenerovaných uzlů</returns>
        private static double SpoctiSumu(double faktorVetveni, int hloubka)
        {
            // Zabránění dělení nulou
            if (Math.Abs(faktorVetveni - 1.0) < MinHodnotaFaktoruVetveni)
            {
                return hloubka;
            }

            return faktorVetveni * (Math.Pow(faktorVetveni, hloubka) - 1.0) / (faktorVetveni - 1.0);
        }
    }
}
