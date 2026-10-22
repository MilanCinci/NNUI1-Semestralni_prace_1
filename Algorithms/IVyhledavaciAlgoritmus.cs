using NNUI1_Semestralni_prace_1.Models;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NNUI1_Semestralni_prace_1.Algorithms
{
    /// <summary>
    /// Rozhraní sloužící k definování metod pro vyhledávací algoritmy
    /// </summary>
    public interface IVyhledavaciAlgoritmus
    {
        /// <summary>
        /// Metoda slouží ke zjištění, zda souřadnice představuje průchozí bílou chodbu
        /// </summary>
        /// <param name="x">X-ová souřadnice bodu</param>
        /// <param name="y">Y-ová souřadnice bodu</param>
        /// <returns>Vrací true, pokud je zadaný bod průchozí chodba, jinak false</returns>
        bool JeVolno(int x, int y);

        /// <summary>
        /// Metoda slouží k nalezení nejlevnější cesty bludištěm ze zadaného startovního stavu agenta do cíle
        /// </summary>
        /// <param name="startAgent">Počáteční stav agenta</param>
        /// <param name="xCil">X-ová souřadnice cílového bodu</param>
        /// <param name="yCil">Y-ová souřadnice cílového bodu</param>
        /// <returns>Vrací objekt <see cref="VysledekHledani"/> obsahující nalezený seznam stavů, množinu prozkoumaných bodů a celkovou cenu cesty</returns>
        VysledekHledani NajdiNejlepsiCestuBludistem(Agent startAgent, int xCil, int yCil);


        /// <summary>
        /// Metoda slouží k asynchronnímu nalezení nejlevnější cesty bludištěm ze zadaného startovního stavu agenta do cíle
        /// </summary>
        /// <param name="startAgent">Počáteční stav agenta</param>
        /// <param name="xCil">X-ová souřadnice cílového bodu</param>
        /// <param name="yCil">Y-ová souřadnice cílového bodu</param>
        /// <param name="onKrokProhledano">Asynchronní callback vyvolaný při expanzi nového uzlu</param>
        /// <param name="cancellationToken">Token umožňující včasné zrušení asynchronního vyhledávání</param>
        /// <param name="pauseEvent">Synchronizační událost sloužící k pozastavení a opětovnému spuštění výpočetního vlákna</param>
        /// <returns>Vrací objekt <see cref="VysledekHledani"/> obsahující nalezený seznam stavů, množinu prozkoumaných bodů a celkovou cenu cesty</returns>
        Task<VysledekHledani> NajdiCestuAsync(
            Agent startAgent,
            int xCil,
            int yCil,
            Func<(int X, int Y), Task> onKrokProhledano,
            CancellationToken cancellationToken,
            ManualResetEventSlim pauseEvent);
    }
}
