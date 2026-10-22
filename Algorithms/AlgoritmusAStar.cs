using NNUI1_Semestralni_prace_1.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NNUI1_Semestralni_prace_1.Algorithms
{
    /// <summary>
    /// Třída sloužící k implementování vyhledávacího algoritmu A* pro nalezení nejlepší cesty
    /// </summary>
    public class AlgoritmusAStar : IVyhledavaciAlgoritmus
    {
        /// <summary>
        /// Vnořená třída pro inicializaci jednotlivých uzlů v algoritmu
        /// </summary>
        private class Uzel
        {
            /// <summary>
            /// Agent, který se nachází v uzlu
            /// </summary>
            public Agent? Agent { get; }

            /// <summary>
            /// Cena uzlu
            /// </summary>
            public int Cena { get; }

            /// <summary>
            /// Heuristika uzlu
            /// </summary>
            public int Heuristika { get; }

            /// <summary>
            /// Odhad ceny procházené cesty
            /// </summary>
            public int OdhadCenyCesty => Heuristika + Cena;

            /// <summary>
            /// Následník (Rodič) daného uzlu
            /// </summary>
            public Uzel? Rodic { get; }

            /// <summary>
            /// Parametrický konstruktor pro inicializaci objektu
            /// </summary>
            /// <param name="agent">Agent v uzlu</param>
            /// <param name="cena">Cena uzlu</param>
            /// <param name="heurestika">Heuristika uzlu</param>
            /// <param name="rodic">Následník (Rodič) uzlu</param>
            public Uzel(Agent? agent, int cena, int heurestika, Uzel? rodic)
            {
                Agent = agent;
                Cena = cena;
                Heuristika = heurestika;
                Rodic = rodic;
            }
        }

        /// <summary>
        /// Konstanta pro stanovení ceny kroku
        /// </summary>
        private const int CenaKroku = 5;

        /// <summary>
        /// Konstanta pro stanovení ceny otočení o 90°
        /// </summary>
        private const int CenaOtoceniO90Stupnu = 2;

        /// <summary>
        /// Konstanta pro stanovení ceny otočení o 180°
        /// </summary>
        private const int CenaOtoceniO180Stupnu = 3;

        /// <summary>
        /// Pole samotného bludiště pro reprezentaci v kódu
        /// </summary>
        private bool[,]? pruchozi;

        /// <summary>
        /// Celková šířka bludiště
        /// </summary>
        private int sirka;

        /// <summary>
        /// Celková výška bludiště
        /// </summary>
        private int vyska;

        /// <summary>
        /// Parametrický konstruktor pro inicializaci objektu
        /// </summary>
        /// <param name="pruchoziMapa">Pole bludiště</param>
        public AlgoritmusAStar(bool[,] pruchoziMapa) 
        {
            pruchozi = pruchoziMapa;
            sirka = pruchozi.GetLength(0);
            vyska = pruchozi.GetLength(1);
        }

        /// <summary>
        /// Metoda slouží ke zjištění, zda souřadnice představuje průchozí bílou chodbu
        /// </summary>
        /// <param name="x">X-ová souřadnice bodu</param>
        /// <param name="y">Y-ová souřadnice bodu</param>
        /// <returns>Vrací true, pokud je zadaný bod průchozí chodba, jinak false</returns>
        /// <exception cref="NullReferenceException">Výjimka se vystaví, pokud pole bludiště je NULL</exception>
        public bool JeVolno(int x, int y)
        {
            if(pruchozi == null)
            {
                throw new NullReferenceException(nameof(pruchozi));
            }

            if(x < 0 || y < 0 || x >= sirka || y >= vyska)
            {
                return false;
            }

            return pruchozi[x, y];
        }

        /// <summary>
        /// Metoda slouží k výpočtu heuristiky h(n) pomocí Manhattanské vzdálenosti
        /// </summary>
        /// <param name="x">Aktuální x-ová souřadnice agenta</param>
        /// <param name="y">Aktuální y-ová souřadnice agenta</param>
        /// <param name="xCil">X-ová souřadnice cílového bodu</param>
        /// <param name="yCil">Y-ová souřadnice cílového bodu</param>
        /// <returns>Vrací odhad minimální ceny cesty z aktuálního pole do cíle v bodech</returns>
        /// <exception cref="ArgumentOutOfRangeException">Výjimka se vystaví, pokud kterákoliv souřadnice leží mimo rozměry bludiště</exception>
        private int VypocitejHeuristiku(int x, int y, int xCil, int yCil)
        {
            if(x < 0 || y < 0 || xCil < 0 || yCil < 0 ||
               x >= sirka || y >= vyska || xCil >= sirka || yCil >= vyska)
            {
                throw new ArgumentOutOfRangeException(nameof(VypocitejHeuristiku), "Zadané souřadnice leží mimo rozměry bludiště!");
            }

            return CenaKroku * (Math.Abs(x - xCil) + Math.Abs(y - yCil));
        }

        /// <summary>
        /// Metoda slouží ke klonování zvoleného agenta
        /// </summary>
        /// <param name="agent">Agent, který má být naklonován</param>
        /// <returns>Vrací naklonovaného agenta</returns>
        /// <exception cref="NullReferenceException">Výjimka se vystaví, pokud je zvolený agent NULL</exception>
        private Agent KlonujAgenta(Agent agent)
        {
            if(agent == null)
            {
                throw new NullReferenceException(nameof(agent));
            }

            return new Agent(agent.SouradniceX, agent.SouradniceY, agent.Avatar, agent.AktualniSmerNatoceni);
        }

        /// <summary>
        /// Metoda slouží k nalezení nejlevnější cesty bludištěm ze zadaného startovního stavu agenta do cíle
        /// </summary>
        /// <param name="startAgent">Počáteční stav agenta</param>
        /// <param name="xCil">X-ová souřadnice cílového bodu</param>
        /// <param name="yCil">Y-ová souřadnice cílového bodu</param>
        /// <returns>Vrací objekt <see cref="VysledekHledani"/> obsahující nalezený seznam stavů, množinu prozkoumaných bodů a celkovou cenu cesty</returns>
        /// <exception cref="ArgumentOutOfRangeException">Výjimka se vystaví, pokud kterákoliv souřadnice leží mimo rozměry bludiště</exception>
        /// <exception cref="NullReferenceException">Výjimka se vystaví, pokud počáteční stav agenta je NULL</exception>
        public VysledekHledani NajdiNejlepsiCestuBludistem(Agent startAgent, int xCil, int yCil)
        {
            if(xCil < 0 || xCil >= sirka || yCil < 0 || yCil >= vyska)
            {
                throw new ArgumentOutOfRangeException(nameof(NajdiNejlepsiCestuBludistem), "Zadané souřadnice leží mimo rozměry bludiště!");
            }

            if(startAgent == null)
            {
                throw new NullReferenceException(nameof(startAgent));
            }

            // Prioritní fronta uzlů, priorita je řazena vzestupně podle OdhadCenyCesty
            PriorityQueue<Uzel, int> uzly = new PriorityQueue<Uzel, int>();

            // Slovník nejlepších cen cest pro konkrétní stav
            Dictionary<ValueTuple<int, int, SmerNatoceni>, int> nejlepsíCena = new Dictionary<ValueTuple<int, int, SmerNatoceni>, int>();

            // Množina všech unikátních souřadnic, které algoritmus expandoval
            HashSet<ValueTuple<int, int>> prohledanePozice = new HashSet<ValueTuple<int, int>> ();

            // Inicializace počátečního uzlu
            ValueTuple<int, int, SmerNatoceni> startKlic = (startAgent.SouradniceX, startAgent.SouradniceY, startAgent.AktualniSmerNatoceni);
            nejlepsíCena[startKlic] = 0;
            int startHeuristika = VypocitejHeuristiku(startAgent.SouradniceX, startAgent.SouradniceY, xCil, yCil);
            Uzel startUzel = new Uzel(startAgent, 0, startHeuristika, null);
            uzly.Enqueue(startUzel, startUzel.OdhadCenyCesty);

            while (uzly.Count > 0)
            {
                Uzel aktualniUzel = uzly.Dequeue();
                Agent? aktualniAgent = aktualniUzel.Agent;

                if (aktualniAgent != null)
                {
                    ValueTuple<int, int, SmerNatoceni> aktualniKlic = (aktualniAgent.SouradniceX, aktualniAgent.SouradniceY,
                        aktualniAgent.AktualniSmerNatoceni);

                    // Pokud se už dříve našel uzel s nižším odhadem ceny, tak se aktuálně zpracovaný uzel přeskočí 
                    if (aktualniUzel.Cena > nejlepsíCena[aktualniKlic])
                    {
                        continue;
                    }

                    prohledanePozice.Add((aktualniAgent.SouradniceX, aktualniAgent.SouradniceY));

                    // Výpis souřadnic při spuštění v IDE
                    if (Debugger.IsAttached)
                    {
                        Debug.WriteLine($"Prohledávám: [{aktualniAgent.SouradniceX}, {aktualniAgent.SouradniceY}], Směr: {aktualniAgent.AktualniSmerNatoceni}");
                    }

                    // Dosažení cílového bodu 
                    if (aktualniAgent.SouradniceX == xCil && aktualniAgent.SouradniceY == yCil)
                    {
                        // Zpětná rekonstrukce cesty přes ukazatele na rodiče
                        List<Agent> cesta = new List<Agent>();
                        Uzel? uzel = aktualniUzel;
                        while (uzel != null)
                        {
                            if(uzel.Agent != null)
                            {
                                cesta.Add(uzel.Agent);
                            }

                            uzel = uzel.Rodic;
                        }

                        // Cesta byla složena od cíle do počátku, proto se musí nakonec otočit
                        cesta.Reverse();
                        return new VysledekHledani(cesta, prohledanePozice, aktualniUzel.Cena);
                    }

                    // Generování 4 možných akcí
                    List<ValueTuple<Agent, int>> vsechnyAkceAgenta = new List<ValueTuple<Agent, int>>();

                    // 1. Krok vpřed (5 bodů)
                    Agent agentKrokVpred = KlonujAgenta(aktualniAgent);
                    agentKrokVpred.PosunSeOPoleDopredu();
                    if (JeVolno(agentKrokVpred.SouradniceX, agentKrokVpred.SouradniceY))
                    {
                        vsechnyAkceAgenta.Add((agentKrokVpred, CenaKroku));
                    }

                    // 2. Otočení o 90° doleva (2 body)
                    Agent agentOtoceni90StupnuVlevo = KlonujAgenta(aktualniAgent);
                    agentOtoceni90StupnuVlevo.OtocSeO90StupnuDoleva();
                    vsechnyAkceAgenta.Add((agentOtoceni90StupnuVlevo, CenaOtoceniO90Stupnu));

                    // 3. Otočení o 90° doprava (2 body)
                    Agent agentOtoceni90StupnuVpravo = KlonujAgenta(aktualniAgent);
                    agentOtoceni90StupnuVpravo.OtocSeO90StupnuDoprava();
                    vsechnyAkceAgenta.Add((agentOtoceni90StupnuVpravo, CenaOtoceniO90Stupnu));

                    // 4. Otočení o 180° (3 body)
                    Agent agentOtoceni180Stupnu = KlonujAgenta(aktualniAgent);
                    agentOtoceni180Stupnu.OtocSeO180Stupnu();
                    vsechnyAkceAgenta.Add((agentOtoceni180Stupnu, CenaOtoceniO180Stupnu));

                    // Vyhodnocení vygenerovaných následovníků
                    foreach (ValueTuple<Agent, int> akce in vsechnyAkceAgenta)
                    {
                        // Nová cena následníka
                        int novaCena = aktualniUzel.Cena + akce.Item2;
                        ValueTuple<int, int, SmerNatoceni> klic = (akce.Item1.SouradniceX, akce.Item1.SouradniceY, 
                            akce.Item1.AktualniSmerNatoceni);

                        // Kontrola, zda tento stav ještě neznáme, nebo zda k němu máme levnější cestu
                        if (!nejlepsíCena.TryGetValue(klic, out int dosavadniCena) || novaCena < dosavadniCena)
                        {
                            nejlepsíCena[klic] = novaCena;
                            int novaHeuristika = VypocitejHeuristiku(akce.Item1.SouradniceX, akce.Item1.SouradniceY, xCil, yCil);
                            Uzel novyUzel = new Uzel(akce.Item1, novaCena, novaHeuristika, aktualniUzel);
                            uzly.Enqueue(novyUzel, novyUzel.OdhadCenyCesty);
                        }
                    }
                }
            }

            // Pokud je cíl v bludišti nepřístupný, vrátí se prázdné výsledky
            return new VysledekHledani(null, prohledanePozice, 0);
        }

        /// <summary>
        /// Metoda slouží k asynchronnímu nalezení nejlevnější cesty bludištěm ze zadaného startovního stavu agenta do cíle
        /// </summary>
        /// <param name="startAgent"></param>
        /// <param name="xCil"></param>
        /// <param name="yCil"></param>
        /// <param name="onKrokProhledano"></param>
        /// <param name="ct"></param>
        /// <param name="pauseEvent"></param>
        /// <returns>Vrací objekt <see cref="VysledekHledani"/> obsahující nalezený seznam stavů, množinu prozkoumaných bodů a celkovou cenu cesty</returns>
        /// <exception cref="ArgumentOutOfRangeException">Výjimka se vystaví, pokud kterákoliv souřadnice leží mimo rozměry bludiště</exception>
        /// <exception cref="NullReferenceException">Výjimka se vystaví, pokud počáteční stav agenta je NULL</exception>
        public async Task<VysledekHledani> NajdiCestuAsync(
            Agent startAgent,
            int xCil,
            int yCil,
            Func<(int X, int Y), Task> onKrokProhledano,
            CancellationToken ct,
            ManualResetEventSlim pauseEvent)
        {
            if (xCil < 0 || xCil >= sirka || yCil < 0 || yCil >= vyska)
            {
                throw new ArgumentOutOfRangeException(nameof(xCil), "Zadané souřadnice leží mimo rozměry bludiště!");
            }

            if (startAgent == null)
            {
                throw new NullReferenceException(nameof(startAgent));
            }

            PriorityQueue<Uzel, int> uzly = new PriorityQueue<Uzel, int>();
            Dictionary<ValueTuple<int, int, SmerNatoceni>, int> nejlepsíCena = new Dictionary<ValueTuple<int, int, SmerNatoceni>, int>();
            HashSet<ValueTuple<int, int>> prohledanePozice = new HashSet<ValueTuple<int, int>>();

            ValueTuple<int, int, SmerNatoceni> startKlic = (startAgent.SouradniceX, startAgent.SouradniceY, startAgent.AktualniSmerNatoceni);
            nejlepsíCena[startKlic] = 0;
            int startHeuristika = VypocitejHeuristiku(startAgent.SouradniceX, startAgent.SouradniceY, xCil, yCil);
            Uzel startUzel = new Uzel(startAgent, 0, startHeuristika, null);
            uzly.Enqueue(startUzel, startUzel.OdhadCenyCesty);

            int pocetUzlu = 0;

            while (uzly.Count > 0)
            {
                ct.ThrowIfCancellationRequested();
                pauseEvent.Wait(ct);

                Uzel aktualniUzel = uzly.Dequeue();
                Agent? aktualniAgent = aktualniUzel.Agent;

                if (aktualniAgent != null)
                {
                    pocetUzlu++;
                    ValueTuple<int, int, SmerNatoceni> aktualniKlic = (aktualniAgent.SouradniceX, aktualniAgent.SouradniceY, aktualniAgent.AktualniSmerNatoceni);

                    if (aktualniUzel.Cena > nejlepsíCena[aktualniKlic])
                    {
                        continue;
                    }

                    // Výpis souřadnic při spuštění v IDE
                    if (Debugger.IsAttached)
                    {
                        Debug.WriteLine($"Prohledávám: [{aktualniAgent.SouradniceX}, {aktualniAgent.SouradniceY}], Směr: {aktualniAgent.AktualniSmerNatoceni}");
                    }

                    var pozice = (aktualniAgent.SouradniceX, aktualniAgent.SouradniceY);
                    if (prohledanePozice.Add(pozice))
                    {
                        await onKrokProhledano(pozice);
                    }

                    // Dosažení cílového bodu
                    if (aktualniAgent.SouradniceX == xCil && aktualniAgent.SouradniceY == yCil)
                    {
                        List<Agent> cesta = new List<Agent>();
                        Uzel? uzel = aktualniUzel;
                        while (uzel != null)
                        {
                            if (uzel.Agent != null)
                            {
                                cesta.Add(uzel.Agent);
                            }
                            uzel = uzel.Rodic;
                        }
                        cesta.Reverse();

                        int hloubka = Math.Max(1, cesta.Count - 1);
                        double bStar = EfektivniFaktorVetveni.Spocti(pocetUzlu, hloubka);

                        return new VysledekHledani(cesta, prohledanePozice, aktualniUzel.Cena, pocetUzlu, bStar);
                    }

                    // Generování 4 možných akcí
                    List<ValueTuple<Agent, int>> vsechnyAkceAgenta = new List<ValueTuple<Agent, int>>();

                    Agent agentKrokVpred = KlonujAgenta(aktualniAgent);
                    agentKrokVpred.PosunSeOPoleDopredu();
                    if (JeVolno(agentKrokVpred.SouradniceX, agentKrokVpred.SouradniceY))
                    {
                        vsechnyAkceAgenta.Add((agentKrokVpred, CenaKroku));
                    }

                    Agent agentOtoceni90StupnuVlevo = KlonujAgenta(aktualniAgent);
                    agentOtoceni90StupnuVlevo.OtocSeO90StupnuDoleva();
                    vsechnyAkceAgenta.Add((agentOtoceni90StupnuVlevo, CenaOtoceniO90Stupnu));

                    Agent agentOtoceni90StupnuVpravo = KlonujAgenta(aktualniAgent);
                    agentOtoceni90StupnuVpravo.OtocSeO90StupnuDoprava();
                    vsechnyAkceAgenta.Add((agentOtoceni90StupnuVpravo, CenaOtoceniO90Stupnu));

                    Agent agentOtoceni180Stupnu = KlonujAgenta(aktualniAgent);
                    agentOtoceni180Stupnu.OtocSeO180Stupnu();
                    vsechnyAkceAgenta.Add((agentOtoceni180Stupnu, CenaOtoceniO180Stupnu));

                    foreach (ValueTuple<Agent, int> akce in vsechnyAkceAgenta)
                    {
                        int novaCena = aktualniUzel.Cena + akce.Item2;
                        ValueTuple<int, int, SmerNatoceni> klic = (akce.Item1.SouradniceX, akce.Item1.SouradniceY, akce.Item1.AktualniSmerNatoceni);

                        if (!nejlepsíCena.TryGetValue(klic, out int dosavadniCena) || novaCena < dosavadniCena)
                        {
                            nejlepsíCena[klic] = novaCena;
                            int novaHeuristika = VypocitejHeuristiku(akce.Item1.SouradniceX, akce.Item1.SouradniceY, xCil, yCil);
                            Uzel novyUzel = new Uzel(akce.Item1, novaCena, novaHeuristika, aktualniUzel);
                            uzly.Enqueue(novyUzel, novyUzel.OdhadCenyCesty);
                        }
                    }
                }
            }

            return new VysledekHledani(null, prohledanePozice, 0, pocetUzlu, 0);
        }
    }
}
