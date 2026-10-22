using NNUI1_Semestralni_prace_1.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace NNUI1_Semestralni_prace_1.Algorithms
{
    /// <summary>
    /// Třída sloužící k implementování vyhledávacího algoritmu BIDI pro nalezení nejlepší cesty
    /// </summary>
    public class AlgoritmusBIDI : IVyhledavaciAlgoritmus
    {
        /// <summary>
        /// Vnořená třída pro inicializaci jednotlivých uzlů v algoritmu
        /// </summary>
        private class Uzel
        {
            /// <summary>
            /// Agent, který se nachází v uzlu
            /// </summary>
            public Agent Agent { get; }

            /// <summary>
            /// Cena uzlu
            /// </summary>
            public int Cena { get; }

            /// <summary>
            /// Následník (Rodič) daného uzlu
            /// </summary>
            public Uzel? Rodic { get; }

            /// <summary>
            /// Parametrický konstruktor pro inicializaci objektu
            /// </summary>
            /// <param name="agent">Agent v uzlu</param>
            /// <param name="cena">Cena uzlu</param>
            /// <param name="rodic">Následník (Rodič) uzlu</param>
            public Uzel(Agent agent, int cena, Uzel? rodic)
            {
                Agent = agent;
                Cena = cena;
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
        private bool[,] pruchozi;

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
        public AlgoritmusBIDI(bool[,] pruchoziMapa)
        {
            pruchozi = pruchoziMapa;
            sirka = pruchoziMapa.GetLength(0);
            vyska = pruchoziMapa.GetLength(1);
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
            if (pruchozi == null)
            {
                throw new NullReferenceException(nameof(pruchozi));
            }

            if (x < 0 || y < 0 || x >= sirka || y >= vyska)
            {
                return false;
            }

            return pruchozi[x, y];
        }


        /// <summary>
        /// Metoda slouží ke klonování zvoleného agenta
        /// </summary>
        /// <param name="agent">Agent, který má být naklonován</param>
        /// <returns>Vrací naklonovaného agenta</returns>
        /// <exception cref="NullReferenceException">Výjimka se vystaví, pokud je zvolený agent NULL</exception>
        private Agent KlonujAgenta(Agent agent)
        {
            if (agent == null)
            {
                throw new NullReferenceException(nameof(agent));
            }

            return new Agent(agent.SouradniceX, agent.SouradniceY, agent.Avatar, agent.AktualniSmerNatoceni);
        }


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
        /// <exception cref="ArgumentOutOfRangeException">Výjimka se vystaví, pokud kterákoliv souřadnice leží mimo rozměry bludiště</exception>
        /// <exception cref="NullReferenceException">Výjimka se vystaví, pokud počáteční stav agenta je NULL</exception>
        public async Task<VysledekHledani> NajdiCestuAsync(
            Agent startAgent,
            int xCil,
            int yCil,
            Func<(int X, int Y), Task> onKrokProhledano, 
            CancellationToken cancellationToken,
            ManualResetEventSlim pauseEvent)
        {
            if (xCil < 0 || xCil >= sirka || yCil < 0 || yCil >= vyska)
            {
                throw new ArgumentOutOfRangeException(nameof(NajdiCestuAsync), "Zadané souřadnice leží mimo rozměry bludiště!");
            }

            if (startAgent == null)
            {
                throw new NullReferenceException(nameof(startAgent));
            }

            // Prioritní fronty pro obousměrné prohledávání
            PriorityQueue<Uzel, int> frontaOtevrenychOdStartu = new PriorityQueue<Uzel, int>();
            PriorityQueue<Uzel, int> frontaOtevrenychOdCile = new PriorityQueue<Uzel, int>();

            // Evidované nejnižší dosažené ceny
            Dictionary<ValueTuple<int, int, SmerNatoceni>, int> nejnizsiCenyOdStartu = new Dictionary<ValueTuple<int, int, SmerNatoceni>, int>();
            Dictionary<ValueTuple<int, int, SmerNatoceni>, int> nejnizsiCenyOdCile = new Dictionary<ValueTuple<int, int, SmerNatoceni>, int>();

            // Mapování klíče stavu na konkrétní uzel pro zpětnou rekonstrukci cesty
            Dictionary<ValueTuple<int, int, SmerNatoceni>, Uzel> mapaUzluOdStartu = new Dictionary<ValueTuple<int, int, SmerNatoceni>, Uzel>();
            Dictionary<ValueTuple<int, int, SmerNatoceni>, Uzel> mapaUzluOdCile = new Dictionary<ValueTuple<int, int, SmerNatoceni>, Uzel>();

            // Rychlý index pro ověření setkání obou vln na stejné pozici
            Dictionary<ValueTuple<int, int>, ValueTuple<int, SmerNatoceni>> nejlepsiStavNaPoziciOdStartu = new Dictionary<ValueTuple<int, int>, ValueTuple<int, SmerNatoceni>>();
            Dictionary<ValueTuple<int, int>, ValueTuple<int, SmerNatoceni>> nejlepsiStavNaPoziciOdCile = new Dictionary<ValueTuple<int, int>, ValueTuple<int, SmerNatoceni>>();

            // Množina všech unikátních souřadnic, které algoritmus navštívil
            HashSet<ValueTuple<int, int>> prohledanePozice = new HashSet<ValueTuple<int, int>>();

            // Inicializace počátečního stavu
            ValueTuple<int, int, SmerNatoceni> klicStartu = (startAgent.SouradniceX, startAgent.SouradniceY, startAgent.AktualniSmerNatoceni);
            Uzel startUzel = new Uzel(startAgent, 0, null);

            nejnizsiCenyOdStartu[klicStartu] = 0;
            mapaUzluOdStartu[klicStartu] = startUzel;
            nejlepsiStavNaPoziciOdStartu[ValueTuple.Create(startAgent.SouradniceX, startAgent.SouradniceY)] = ValueTuple.Create(0, startAgent.AktualniSmerNatoceni);
            frontaOtevrenychOdStartu.Enqueue(startUzel, 0);

            // Inicializace cílového stavu
            foreach (SmerNatoceni smer in Enum.GetValues<SmerNatoceni>())
            {
                Agent cilovyAgent = new Agent(xCil, yCil, null, smer);
                ValueTuple<int, int, SmerNatoceni> klicCile = (xCil, yCil, smer);
                Uzel cilUzel = new Uzel(cilovyAgent, 0, null);

                nejnizsiCenyOdCile[klicCile] = 0;
                mapaUzluOdCile[klicCile] = cilUzel;
                frontaOtevrenychOdCile.Enqueue(cilUzel, 0);
            }

            nejlepsiStavNaPoziciOdCile[(xCil, yCil)] = (0, SmerNatoceni.Sever);

            int nejnizsiNalezenaCenaSpojeni = int.MaxValue;
            ValueTuple<Uzel, Uzel>? nejlepsiNalezeneSpojeni = null;
            int celkovyPocetExpandovanychUzlu = 0;

            // Prohledávání prostoru
            while (frontaOtevrenychOdStartu.Count > 0 && frontaOtevrenychOdCile.Count > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
                pauseEvent.Wait(cancellationToken);

                // Pokud nalezené spojení už nemůže být překonáno žádnou větví ve frontách, tak se cyklus ukončí
                if (nejlepsiNalezeneSpojeni.HasValue &&
                    (frontaOtevrenychOdStartu.Peek().Cena + frontaOtevrenychOdCile.Peek().Cena >= nejnizsiNalezenaCenaSpojeni))
                {
                    break;
                }

                // Určení, který uzel má menší cenu na začátku fronty
                bool expandujemeSmeremOdStartu = frontaOtevrenychOdStartu.Peek().Cena <= frontaOtevrenychOdCile.Peek().Cena;

                PriorityQueue<Uzel, int> aktivniFronta;
                Dictionary<ValueTuple<int, int, SmerNatoceni>, int> aktivniNejnizsiCeny;
                Dictionary<ValueTuple<int, int, SmerNatoceni>, Uzel> aktivniMapaUzlu;
                Dictionary<ValueTuple<int, int>, ValueTuple<int, SmerNatoceni>> aktivniIndexPozic;
                Dictionary<ValueTuple<int, int>, ValueTuple<int, SmerNatoceni>> protilehlyIndexPozic;
                Dictionary<ValueTuple<int, int, SmerNatoceni>, Uzel> protilehlaMapaUzlu;

                if (expandujemeSmeremOdStartu)
                {
                    // Směr: expanze od startu směrem k cíli
                    aktivniFronta = frontaOtevrenychOdStartu;
                    aktivniNejnizsiCeny = nejnizsiCenyOdStartu;
                    aktivniMapaUzlu = mapaUzluOdStartu;
                    aktivniIndexPozic = nejlepsiStavNaPoziciOdStartu;

                    protilehlyIndexPozic = nejlepsiStavNaPoziciOdCile;
                    protilehlaMapaUzlu = mapaUzluOdCile;
                }

                else
                {
                    // Směr: expanze od cíle směrem ke startu
                    aktivniFronta = frontaOtevrenychOdCile;
                    aktivniNejnizsiCeny = nejnizsiCenyOdCile;
                    aktivniMapaUzlu = mapaUzluOdCile;
                    aktivniIndexPozic = nejlepsiStavNaPoziciOdCile;

                    protilehlyIndexPozic = nejlepsiStavNaPoziciOdStartu;
                    protilehlaMapaUzlu = mapaUzluOdStartu;
                }

                Uzel aktualniUzel = aktivniFronta.Dequeue();
                celkovyPocetExpandovanychUzlu++;

                // Výpis souřadnic při spuštění v IDE
                if (Debugger.IsAttached)
                {
                    Debug.WriteLine($"Prohledávám: [{aktualniUzel.Agent.SouradniceX}, {aktualniUzel.Agent.SouradniceY}], Směr: {aktualniUzel.Agent.AktualniSmerNatoceni}");
                }

                ValueTuple<int, int, SmerNatoceni> klicAktualnihoStavu = (aktualniUzel.Agent.SouradniceX, aktualniUzel.Agent.SouradniceY, aktualniUzel.Agent.AktualniSmerNatoceni);

                // Pokud byl už tento stav nalezen levnější jinou větví, přeskočí se
                if (aktualniUzel.Cena > aktivniNejnizsiCeny[klicAktualnihoStavu])
                {
                    continue;
                }

                ValueTuple<int, int> aktualniPozice = (aktualniUzel.Agent.SouradniceX, aktualniUzel.Agent.SouradniceY);
                if (prohledanePozice.Add(aktualniPozice))
                {
                    await onKrokProhledano(aktualniPozice);
                }

                // Kontrola, zda protější vlna již navštívila stejnou pozici [X, Y]
                if (protilehlyIndexPozic.TryGetValue(aktualniPozice, out ValueTuple<int, SmerNatoceni> protilehlyStavNaPozici))
                {
                    ValueTuple<int, int, SmerNatoceni> klicProtilehlehoStavu = (aktualniPozice.Item1, aktualniPozice.Item2, protilehlyStavNaPozici.Item2);
                    if (protilehlaMapaUzlu.TryGetValue(klicProtilehlehoStavu, out var protilehlyUzel))
                    {
                        int cenaZaOtoceni = SpoctiCenuOtoceni(aktualniUzel.Agent.AktualniSmerNatoceni, protilehlyStavNaPozici.Item2);
                        int celkovaCenaSpojeni = aktualniUzel.Cena + protilehlyStavNaPozici.Item1 + cenaZaOtoceni;

                        if (celkovaCenaSpojeni < nejnizsiNalezenaCenaSpojeni)
                        {
                            nejnizsiNalezenaCenaSpojeni = celkovaCenaSpojeni;

                            if (expandujemeSmeremOdStartu)
                            {
                                nejlepsiNalezeneSpojeni = ValueTuple.Create(aktualniUzel, protilehlyUzel);
                            }

                            else
                            {
                                nejlepsiNalezeneSpojeni = ValueTuple.Create(protilehlyUzel, aktualniUzel);
                            }
                        }
                    }
                }

                // Generování možných akcí agenta podle směru prohledávání
                IEnumerable<(Agent Naslednik, int CenaAkce)> mozneAkce;
                if (expandujemeSmeremOdStartu)
                {
                    mozneAkce = GenerujAkceDopredu(aktualniUzel.Agent);
                }
                else
                {
                    mozneAkce = GenerujAkceDozadu(aktualniUzel.Agent);
                }

                foreach (var (naslednikAgent, cenaTetoAkce) in mozneAkce)
                {
                    int novaDosazenaCena = aktualniUzel.Cena + cenaTetoAkce;
                    ValueTuple<int, int, SmerNatoceni> klicNaslednika = (naslednikAgent.SouradniceX, naslednikAgent.SouradniceY, naslednikAgent.AktualniSmerNatoceni);

                    // Pokud se našla lepší/levnější cesta do stavu následníka
                    if (!aktivniNejnizsiCeny.TryGetValue(klicNaslednika, out int dosavadniCena) || novaDosazenaCena < dosavadniCena)
                    {
                        aktivniNejnizsiCeny[klicNaslednika] = novaDosazenaCena;
                        Uzel novyUzel = new Uzel(naslednikAgent, novaDosazenaCena, aktualniUzel);
                        aktivniMapaUzlu[klicNaslednika] = novyUzel;
                        aktivniFronta.Enqueue(novyUzel, novaDosazenaCena);

                        ValueTuple<int, int> poziceNaslednika = (naslednikAgent.SouradniceX, naslednikAgent.SouradniceY);
                        if (!aktivniIndexPozic.TryGetValue(poziceNaslednika, out ValueTuple<int, SmerNatoceni> nejlepsiZaznamNaPozici) ||
                            novaDosazenaCena < nejlepsiZaznamNaPozici.Item1)
                        {
                            aktivniIndexPozic[poziceNaslednika] = (novaDosazenaCena, naslednikAgent.AktualniSmerNatoceni);
                        }
                    }
                }
            }

            // Vyhodnocení výsledku
            if (!nejlepsiNalezeneSpojeni.HasValue)
            {
                return new VysledekHledani(null, prohledanePozice, 0, celkovyPocetExpandovanychUzlu, 0);
            }

            // Item1 = UzelOdStartu, Item2 = UzelOdCile
            List<Agent> vyslednaCesta = RekonstruujCestu(nejlepsiNalezeneSpojeni.Value.Item1, nejlepsiNalezeneSpojeni.Value.Item2);
            int hloubkaCesty = Math.Max(1, vyslednaCesta.Count - 1);
            double efektivniFaktorVetveni = EfektivniFaktorVetveni.Spocti(celkovyPocetExpandovanychUzlu, hloubkaCesty);

            return new VysledekHledani(
                vyslednaCesta,
                prohledanePozice,
                nejnizsiNalezenaCenaSpojeni,
                celkovyPocetExpandovanychUzlu,
                efektivniFaktorVetveni);
        }

        /// <summary>
        /// Metoda slouží ke spočítání ceny otočení agenta
        /// </summary>
        /// <param name="zeSmeru">Směr natočení, na který se aktuálně agent kouká</param>
        /// <param name="doSmeru">Směr natočení, do kterého chceme agenta otočit</param>
        /// <returns>Vrací cenu otočení</returns>
        private static int SpoctiCenuOtoceni(SmerNatoceni zeSmeru, SmerNatoceni doSmeru)
        {
            // Už se agenta kouká správně, žádný rozdíl
            if (zeSmeru == doSmeru)
            {
                return 0;
            }

            // Koukají přesně proti sobě, otočení o 180°
            if ((zeSmeru == SmerNatoceni.Sever && doSmeru == SmerNatoceni.Jih) ||
                (zeSmeru == SmerNatoceni.Jih && doSmeru == SmerNatoceni.Sever) ||
                (zeSmeru == SmerNatoceni.Vychod && doSmeru == SmerNatoceni.Zapad) ||
                (zeSmeru == SmerNatoceni.Zapad && doSmeru == SmerNatoceni.Vychod))
            {
                return CenaOtoceniO180Stupnu;
            }

            return CenaOtoceniO90Stupnu;
        }

        /// <summary>
        /// Metoda slouží k vygenerování platných následujících stavů agenta při pohybu vpřed
        /// </summary>
        /// <param name="agent">Aktuální agent</param>
        /// <returns>Vrací kolekci možných následníků s cenou jednotlivých akcí</returns>
        private List<(Agent, int)> GenerujAkceDopredu(Agent agent)
        {
            List<(Agent, int)> akce = new List<(Agent, int)>();
            Agent krok = KlonujAgenta(agent);
            krok.PosunSeOPoleDopredu();
            if (JeVolno(krok.SouradniceX, krok.SouradniceY))
            {
                akce.Add((krok, CenaKroku));
            }

            // Otočení na místě o 90° doleva
            Agent agentVlevo = KlonujAgenta(agent); 
            agentVlevo.OtocSeO90StupnuDoleva(); 
            akce.Add((agentVlevo, CenaOtoceniO90Stupnu));

            // Otočení na místě o 90° doprava
            var agentVpravo = KlonujAgenta(agent); 
            agentVpravo.OtocSeO90StupnuDoprava(); 
            akce.Add((agentVpravo, CenaOtoceniO90Stupnu));

            // Otočení na místě o 180°
            Agent agentO180Stupnu = KlonujAgenta(agent); 
            agentO180Stupnu.OtocSeO180Stupnu(); 
            akce.Add((agentO180Stupnu, CenaOtoceniO180Stupnu));

            return akce;
        }

        /// <summary>
        /// Metoda slouží k vygenerování platných předchozích stavů agenta při pohybu vzad
        /// </summary>
        /// <param name="agent">Stav agenta ve zpětné vlně</param>
        /// <returns>Vrací kolekci možných předchůdců s cenou jednotlivých akcí</returns>
        private List<(Agent, int)> GenerujAkceDozadu(Agent agent)
        {
            List <(Agent, int)> akce = new List<(Agent, int)>();
            Agent krok = KlonujAgenta(agent);

            // Inverzní krok
            switch (krok.AktualniSmerNatoceni)
            {
                case SmerNatoceni.Sever:
                    krok.SouradniceY++;
                    break;

                case SmerNatoceni.Jih:
                    krok.SouradniceY--;
                    break;

                case SmerNatoceni.Vychod:
                    krok.SouradniceX--;
                    break;

                case SmerNatoceni.Zapad:
                    krok.SouradniceX++;
                    break;
            }

            //Kontrola, zda předchozí buňka byla volná chodba
            if (JeVolno(krok.SouradniceX, krok.SouradniceY))
            {
                akce.Add((krok, CenaKroku));
            }

            // Otočení na místě o 90° doprava
            var agentVpravo = KlonujAgenta(agent);
            agentVpravo.OtocSeO90StupnuDoprava();
            akce.Add((agentVpravo, CenaOtoceniO90Stupnu));

            // Otočení na místě o 90° doleva
            Agent agentVlevo = KlonujAgenta(agent);
            agentVlevo.OtocSeO90StupnuDoleva();
            akce.Add((agentVlevo, CenaOtoceniO90Stupnu));

            // Otočení na místě o 180°
            Agent agentO180Stupnu = KlonujAgenta(agent);
            agentO180Stupnu.OtocSeO180Stupnu();
            akce.Add((agentO180Stupnu, CenaOtoceniO180Stupnu));

            return akce;
        }

        /// <summary>
        /// Metoda slouží k rekonstrukci trasy agenta od startu až do cíle spojením dopředné a zpětné větve stromu
        /// </summary>
        /// <param name="uzelOdStartu">Uzel v místě setkání dosažený z dopředného směru (od startu)</param>
        /// <param name="uzelOdCile">Uzel v místě setkání dosažený ze zpětného směru (od cíle)</param>
        /// <returns>Vrací seznam po sobě jdoucích stavů agenta tvořících optimální cestu</returns>
        private List<Agent> RekonstruujCestu(Uzel uzelOdStartu, Uzel uzelOdCile)
        {
            List<Agent> cesta = new List<Agent>();
            Uzel? aktualniUzel = uzelOdStartu;

            // Zpětný průchod od místa setkání ke startu
            while (aktualniUzel != null)
            {
                cesta.Add(aktualniUzel.Agent);
                aktualniUzel = aktualniUzel.Rodic;
            }

            // Obrácení pořadí, aby cesta začínala startem a končila v místě setkání
            cesta.Reverse();

            // Doplnění cesty od místa setkání do cíle
            aktualniUzel = uzelOdCile.Rodic;
            while (aktualniUzel != null)
            {
                cesta.Add(aktualniUzel.Agent);
                aktualniUzel = aktualniUzel.Rodic;
            }

            return cesta;
        }

        /// <summary>
        /// Metoda slouží k nalezení nejlevnější cesty bludištěm ze zadaného startovního stavu agenta do cíle
        /// </summary>
        /// <param name="startAgent">Počáteční stav agenta</param>
        /// <param name="xCil">X-ová souřadnice cílového bodu</param>
        /// <param name="yCil">Y-ová souřadnice cílového bodu</param>
        /// <returns>Vrací objekt <see cref="VysledekHledani"/> obsahující nalezený seznam stavů, množinu prozkoumaných bodů a celkovou cenu cesty</returns>
        public VysledekHledani NajdiNejlepsiCestuBludistem(Agent startAgent, int xCil, int yCil)
        {
            throw new NotImplementedException($"Tato metoda {nameof(NajdiNejlepsiCestuBludistem)} není naimplementována, protože v dané verzi programu není potřeba synchronně!");
        }
    }
}