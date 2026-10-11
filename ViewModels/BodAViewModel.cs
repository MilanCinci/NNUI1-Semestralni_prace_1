using NNUI1_Semestralni_prace_1.Algorithms;
using NNUI1_Semestralni_prace_1.Commands;
using NNUI1_Semestralni_prace_1.Models;
using NNUI1_Semestralni_prace_1.Perzistence;
using NNUI1_Semestralni_prace_1.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace NNUI1_Semestralni_prace_1.ViewModels
{
    /// <summary>
    /// ViewModel pro obsluhu metod pro vyřešení bodu A
    /// </summary>
    public class BodAViewModel : BaseViewModel
    {
        private const string VychoziZpravaStatus = "Načtěte bludiště.";
        private const string VychoziZpravaCenaCesty = "Cena cesty: -";
        private const string NazevSouboruBludiste = "Bludiste.bmp";
        private const string NazevSouboruAgentPohledNahoru = "Agent_Looking_Up.png";
        private const string NazevSouboruAgentPohledDolu = "Agent_Looking_Down.png";
        private const string NazevSouboruAgentPohledVlevo = "Agent_Looking_Left.png";
        private const string NazevSouboruAgentPohledVpravo = "Agent_Looking_Right.png";

        /// <summary>
        /// Konstanta pro každý pixel, který zabírá 4 bajty v paměti (R, G, B, alpha)
        /// </summary>
        private const int PocetBajtuProStride = 4;

        /// <summary>
        /// Konstanta pro zachycení barevnosti stěny a pole v bludišti
        /// </summary>
        private const int PolovinaBarevnehoSpektra = 128;

        /// <summary>
        /// Konstanta pro definování výchozích X-ových, Y-ových souřadnic počátečního bodu
        /// </summary>
        private const int VychoziSouradniceStartu = 1;

        /// <summary>
        /// Konstanta pro definování výchozích X-ových, Y-ových souřadnic cílového bodu
        /// </summary>
        private const int VychoziSouradniceCile = 5;

        /// <summary>
        /// Servis pro správu dialogů
        /// </summary>
        private readonly IDialogService _dialogService;

        /// <summary>
        /// Pole samotného bludiště pro reprezentaci v kódu
        /// </summary>
        private bool[,]? pruchoziMapa;

        /// <summary>
        /// Očištěné bludiště se správně sestavenými pixely
        /// </summary>
        private byte[]? cistePixely;

        /// <summary>
        /// Celková šířka bludiště
        /// </summary>
        private int sirkaBludiste;

        /// <summary>
        /// Celková výška bludiště
        /// </summary>
        private int vyskaBludiste;

        /// <summary>
        /// Celkový počet bajtů, který v paměti počítače zabírá jeden řádek obrázku
        /// </summary>
        private int stride;

        /// <summary>
        /// Obrázek (Sprite) agenta, jak kouká nahoru
        /// </summary>
        private BitmapImage? agentPohledNahoru;

        /// <summary>
        /// Obrázek (Sprite) agenta, jak kouká dolů
        /// </summary>
        private BitmapImage? agentPohledDolu;

        /// <summary>
        /// Obrázek (Sprite) agenta, jak kouká vlevo
        /// </summary>
        private BitmapImage? agentPohledVlevo;

        /// <summary>
        /// Obrázek (Sprite) agenta, jak kouká vpravo
        /// </summary>
        private BitmapImage? agentPohledVpravo;

        /// <summary>
        /// X-ová souřadnice agenta v bludišti
        /// </summary>
        private int souradniceXAgenta = VychoziSouradniceStartu;

        /// <summary>
        /// X-ová souřadnice agenta v bludišti
        /// </summary>
        public int SouradniceXAgenta 
        {
            get => souradniceXAgenta;
            set 
            {
                SetField(ref souradniceXAgenta, value);
            }
        }

        /// <summary>
        /// Y-ová souřadnice agenta v bludišti
        /// </summary>
        private int souradniceYAgenta = VychoziSouradniceStartu;

        /// <summary>
        /// Y-ová souřadnice agenta v bludišti
        /// </summary>
        public int SouradniceYAgenta
        {
            get => souradniceYAgenta;
            set
            {
                SetField(ref souradniceYAgenta, value);
            }
        }

        /// <summary>
        /// X-ová souřadnice počatečního bodu v bludišti
        /// </summary>
        private int startX = VychoziSouradniceStartu;

        /// <summary>
        /// X-ová souřadnice počatečního bodu v bludišti
        /// </summary>
        public int StartX
        {
            get => startX;
            set
            {
                SetField(ref startX, value);
            }
        }

        /// <summary>
        /// Y-ová souřadnice počatečního bodu v bludišti
        /// </summary>
        private int startY = VychoziSouradniceStartu;

        /// <summary>
        /// Y-ová souřadnice počatečního bodu v bludišti
        /// </summary>
        public int StartY
        {
            get => startY;
            set
            {
                SetField(ref startY, value);
            }
        }

        /// <summary>
        /// X-ová souřadnice cílového bodu v bludišti
        /// </summary>
        private int cilX = VychoziSouradniceCile;

        /// <summary>
        /// Y-ová souřadnice cílového bodu v bludišti
        /// </summary>
        public int CilX 
        {
            get => cilX;
            set
            {
                SetField(ref cilX, value);
            }
        }

        /// <summary>
        /// Y-ová souřadnice cílového bodu v bludišti
        /// </summary>
        private int cilY = VychoziSouradniceCile;

        /// <summary>
        /// Y-ová souřadnice cílového bodu v bludišti
        /// </summary>
        public int CilY 
        {
            get => cilY;
            set
            {
                SetField(ref cilY, value);
            }
        }

        /// <summary>
        /// Zpráva s informací o stavu aplikace
        /// </summary>
        private string statusZprava = VychoziZpravaStatus;

        /// <summary>
        /// Zpráva s informací o stavu aplikace
        /// </summary>
        public string StatusZprava 
        {
            get => statusZprava;
            set
            {
                SetField(ref statusZprava, value);
            }
        }

        /// <summary>
        /// Zpráva s informací o ceně nalezené cesty
        /// </summary>
        private string cenaZprava = VychoziZpravaCenaCesty;

        /// <summary>
        /// Zpráva s informací o ceně nalezené cesty
        /// </summary>
        public string CenaZprava 
        { 
            get => cenaZprava;
            set
            {
                SetField(ref cenaZprava, value);
            }
        }

        /// <summary>
        /// Překreslovací obrázek bludiště
        /// </summary>
        private WriteableBitmap? bludiste;

        /// <summary>
        /// Překreslovací obrázek bludiště
        /// </summary>
        public WriteableBitmap? Bludiste 
        { 
            get => bludiste;
            set
            {
                SetField(ref bludiste, value);
            } 
        }

        /// <summary>
        /// Aktuálně zvolený avatar agenta
        /// </summary>
        private ImageSource? agentAktualniAvatar;

        /// <summary>
        /// Aktuálně zvolený avatar agenta
        /// </summary>
        public ImageSource? AgentAktualniAvatar
        {
            get => agentAktualniAvatar;
            set
            {
                SetField(ref agentAktualniAvatar, value);
            }
        }

        /// <summary>
        /// Aktuálně vybraný směr natočení agenta
        /// </summary>
        private SmerNatoceni vybranySmer;

        /// <summary>
        /// Aktuálně vybraný směr natočení agenta
        /// </summary>
        public SmerNatoceni VybranySmer
        {
            get => vybranySmer;
            set
            {
                if (SetField(ref vybranySmer, value))
                {
                    AktualizujAvatara(value);
                }
            }
        }

        /// <summary>
        /// Všechny dostupné směry natočení v Enum SmerNatoceni
        /// </summary>
        public IEnumerable<SmerNatoceni> DostupneSmery => Enum.GetValues<SmerNatoceni>();

        /* Jednotlivé obslužné příkazy (commands) */ 
        public ICommand SpustitCommand { get; }

        /// <summary>
        /// Parametrický konstruktor pro inicializaci ViewModelu
        /// </summary>
        /// <param name="dialogService">Služba pro správu dialogů</param>
        public BodAViewModel(IDialogService dialogService)
        {
            _dialogService = dialogService;

            SpustitCommand = new RelayCommand(_ => SpustHledani());
            NactiAvatary();
            NactiBludiste(NazevSouboruBludiste);
            AktualizujAvatara(VybranySmer);
            PreklesiBody();
        }

        /// <summary>
        /// Metoda slouží k načtení jednotlivých obrázků (sprites) agenta ze souborů
        /// </summary>
        private void NactiAvatary()
        {
            try
            {
                agentPohledNahoru = SpravaSouboru.NactiObrazek(NazevSouboruAgentPohledNahoru);
                agentPohledDolu = SpravaSouboru.NactiObrazek(NazevSouboruAgentPohledDolu);
                agentPohledVlevo = SpravaSouboru.NactiObrazek(NazevSouboruAgentPohledVlevo);
                agentPohledVpravo = SpravaSouboru.NactiObrazek(NazevSouboruAgentPohledVpravo);
            }

            catch(Exception ex)
            {
                _dialogService.ShowError(ex.Message);
            }
        }

        /// <summary>
        /// Metoda slouží k aktualizaci obrázku (sprite) agenta podle zvoleného směru natočení
        /// </summary>
        /// <param name="smer">Směr natočení agenta</param>
        private void AktualizujAvatara(SmerNatoceni smer)
        {
            switch (smer)
            {
                case SmerNatoceni.Sever:
                    AgentAktualniAvatar = agentPohledNahoru;
                    break;

                case SmerNatoceni.Jih:
                    AgentAktualniAvatar = agentPohledDolu;
                    break;

                case SmerNatoceni.Vychod:
                    AgentAktualniAvatar = agentPohledVpravo;
                    break;

                case SmerNatoceni.Zapad:
                    AgentAktualniAvatar = agentPohledVlevo;
                    break;

                default:
                    AgentAktualniAvatar = null;
                    break;
            }
        }

        /// <summary>
        /// Metoda slouží k načtení bludiště ze souboru na WriteableBitmap
        /// </summary>
        /// <param name="soubor">Název souboru</param>
        private void NactiBludiste(string soubor)
        {
            try
            {
                BitmapImage? bludiste = SpravaSouboru.NactiObrazek(soubor);
                if(bludiste == null)
                {
                    throw new NullReferenceException("Bludiště se nepodařilo načíst!");
                }

                // Standardizace formátu pixelů na Bgr32(Blue, Green, Red)
                FormatConvertedBitmap bgr = new FormatConvertedBitmap(bludiste, PixelFormats.Bgr32, null, 0);

                sirkaBludiste = bgr.PixelWidth;
                vyskaBludiste = bgr.PixelHeight;

                // Určení šířky jednoho řádku v bajtech v paměti               
                stride = sirkaBludiste * PocetBajtuProStride;

                // Uložení celého očištěného obrázku
                cistePixely = new byte[vyskaBludiste * stride];
                bgr.CopyPixels(cistePixely, stride, 0);

                // Matice průchodnosti
                pruchoziMapa = new bool[sirkaBludiste, vyskaBludiste];

                for (int y = 0; y < vyskaBludiste; y++)
                {
                    for (int x = 0; x < sirkaBludiste; x++)
                    {
                        // Výpočet počátečního indexu pro pixel
                        int indexPixelu = y * stride + x * PocetBajtuProStride;

                        // Načtení barevných složek (ve formátu Bgr32)
                        byte blue = cistePixely[indexPixelu];
                        byte green = cistePixely[indexPixelu + 1];
                        byte red = cistePixely[indexPixelu + 2];

                        pruchoziMapa[x, y] = JePixelBilaChodbaVBludisti(blue, green, red);
                    }
                }

                Bludiste = new WriteableBitmap(bgr);
                StatusZprava = $"Bludiště bylo úspěšně načteno ({sirkaBludiste}x{vyskaBludiste} px)";
            }

            catch (Exception ex)
            {
                _dialogService.ShowError(ex.Message);
            }
        }

        /// <summary>
        /// Metoda slouží ke spuštění vyhledávacího algoritmu A*
        /// </summary>
        private void SpustHledani()
        {
            if (pruchoziMapa == null || cistePixely == null || Bludiste == null)
            {
                return;
            }

            try
            {
                AlgoritmusAStar algoritmusAStar = new AlgoritmusAStar(pruchoziMapa);

                if (!algoritmusAStar.JeVolno(StartX, StartY) || !algoritmusAStar.JeVolno(CilX, CilY))
                {
                    StatusZprava = "Chyba: Start nebo Cíl leží ve zdi (černé pole)!";
                    _dialogService.ShowWarning("Start nebo cíl leží ve stěně (černé pole), hledání cesty nemhohlo být spuštěno!");
                    return;
                }

                Agent agent = new Agent(StartX, StartY, null, VybranySmer);
                VysledekHledani vysledek = algoritmusAStar.NajdiNejlepsiCestuBludistem(agent, CilX, CilY);

                // Kopie původního obrázku pro čisté překreslení
                byte[] pixely = (byte[])cistePixely.Clone();

                // Modrá barva – prohledaný prostor (BGR: B=255, G=0, R=0)
                foreach ((int x, int y) in vysledek.ProhledanePozice)
                {
                    // Výpočet počátečního indexu pro pixel
                    int indexPixelu = y * stride + x * PocetBajtuProStride;

                    // Blue
                    pixely[indexPixelu] = PolovinaBarevnehoSpektra * 2 - 1;

                    // Green
                    pixely[indexPixelu + 1] = 0;

                    // Red
                    pixely[indexPixelu + 2] = 0;
                }

                // Červená barva – výsledná cesta (BGR: B=0, G=0, R=255)
                if (vysledek.Cesta != null)
                {
                    foreach (Agent prochazenyAgent in vysledek.Cesta)
                    {
                        // Výpočet počátečního indexu pro pixel
                        int indexPixelu = prochazenyAgent.SouradniceY * stride + prochazenyAgent.SouradniceX * PocetBajtuProStride;

                        // Blue
                        pixely[indexPixelu] = 0;

                        // Green
                        pixely[indexPixelu + 1] = 0;

                        // Red
                        pixely[indexPixelu + 2] = PolovinaBarevnehoSpektra * 2 - 1;
                    }

                    Agent cilovyAgent = vysledek.Cesta[^1];
                    SouradniceXAgenta = cilovyAgent.SouradniceX;
                    SouradniceYAgenta = cilovyAgent.SouradniceY;
                    AktualizujAvatara(cilovyAgent.AktualniSmerNatoceni);

                    StatusZprava = "Cesta byla úspěšně nalezena!";
                    CenaZprava = $"Cena cesty: {vysledek.CelkovaCena} bodů (kroků: {vysledek.Cesta.Count - 1})";
                }

                else
                {
                    // Zvýraznění cíle (fialový čtvereček)
                    ZvyrazniBod(pixely, CilX, CilY, PolovinaBarevnehoSpektra, 0, PolovinaBarevnehoSpektra * 2 - 1);
                    AgentAktualniAvatar = null;
                    StatusZprava = "Cesta nebyla nalezena!";
                    CenaZprava = "Cena cesty: -";
                }

                // Překreslení procházeného bludiště
                Bludiste.WritePixels(new Int32Rect(0, 0, sirkaBludiste, vyskaBludiste), pixely, stride, 0);
            }

            catch (Exception ex)
            {
                _dialogService.ShowError(ex.Message);
            }
        }

        /// <summary>
        /// Metoda slouží k nastavení počátečního bodu v bludišti podle zvolených souřadnic
        /// </summary>
        /// <param name="x">X-ová souřadnice startu</param>
        /// <param name="y">Y-ová souřadnice startu</param>
        public void NastavStart(int x, int y)
        {
            if (pruchoziMapa == null)
            {
                return;
            }

            try
            {
                if (x < 0 || x >= sirkaBludiste || y < 0 || y >= vyskaBludiste || !pruchoziMapa[x, y])
                {
                    StatusZprava = $"Pozice [{x}, {y}] je stěna! Vyberte bílé pole.";
                    _dialogService.ShowInfo(StatusZprava);
                    return;
                }

                StartX = x;
                StartY = y;
                SouradniceXAgenta = x;
                SouradniceYAgenta = y;
                StatusZprava = $"Start nastaven na [{x}, {y}]";

                AktualizujAvatara(VybranySmer);
                PreklesiBody();
            }

            catch (Exception ex)
            {
                _dialogService.ShowError(ex.Message);
            }
        }

        /// <summary>
        /// Metoda slouží k nastavení cílového bodu v bludišti podle zvolených souřadnic
        /// </summary>
        /// <param name="x">X-ová souřadnice cíle</param>
        /// <param name="y">Y-ová souřadnice cíle</param>
        public void NastavCil(int x, int y)
        {
            if (pruchoziMapa == null)
            {
                return;
            }

            try
            {
                if (x < 0 || x >= sirkaBludiste || y < 0 || y >= vyskaBludiste || !pruchoziMapa[x, y])
                {
                    StatusZprava = $"Pozice [{x}, {y}] je stěna! Vyberte bílé pole.";
                    _dialogService.ShowInfo(StatusZprava);
                    return;
                }

                CilX = x;
                CilY = y;
                SouradniceXAgenta = StartX;
                SouradniceYAgenta = StartY;
                if(AgentAktualniAvatar == null)
                {
                    AktualizujAvatara(VybranySmer);
                }

                StatusZprava = $"Cíl nastaven na [{x}, {y}]";
                PreklesiBody();
            }

            catch (Exception ex)
            {
                _dialogService.ShowError(ex.Message);
            }
        }

        /// <summary>
        /// Metoda slouží k zjištění, zda je načtený pixel bludiště stěna nebo průchozí chodba
        /// </summary>
        /// <param name="blue">Hodnota modrého kanálu (0-255)</param>
        /// <param name="green">Hodnota zeleného kanálu (0-255)</param>
        /// <param name="red">Hodnota červeného kanálu (0-255)</param>
        /// <returns>Vrací true, pokud pixel je bílá chodba jinak false</returns>
        private bool JePixelBilaChodbaVBludisti(int blue, int green, int red)
        {
            if(blue < 0 || blue > PolovinaBarevnehoSpektra * 2)
            {
                throw new ArgumentOutOfRangeException(nameof(blue), $"Hodnota barevného kanálu {nameof(blue)} není v rozmezí 0-{PolovinaBarevnehoSpektra * 2 - 1}!");
            }

            if(green < 0 || green > PolovinaBarevnehoSpektra * 2)
            {
                throw new ArgumentOutOfRangeException(nameof(green), $"Hodnota barevného kanálu {nameof(green)} není v rozmezí 0-{PolovinaBarevnehoSpektra * 2 - 1}!");
            }

            if(red < 0 || red > PolovinaBarevnehoSpektra * 2)
            {
                throw new ArgumentOutOfRangeException(nameof(red), $"Hodnota barevného kanálu {nameof(red)} není v rozmezí 0-{PolovinaBarevnehoSpektra * 2 - 1}!");
            }

            // Binarizace: Pokud jsou všechny složky světlejší než polovina spektra (128)
            return red > PolovinaBarevnehoSpektra && green > PolovinaBarevnehoSpektra && blue > PolovinaBarevnehoSpektra;
        }

        /// <summary>
        /// Metoda slouží k vykreslení počátečního a cílového bodu v bludišti
        /// </summary>
        private void PreklesiBody()
        {
            if (cistePixely == null || Bludiste == null)
            {
                return;
            }

            try
            {
                byte[] pixely = (byte[])cistePixely.Clone();

                // Zvýraznění startu (zelený čtvereček)
                ZvyrazniBod(pixely, StartX, StartY, 0, 200, 0);

                // Zvýraznění cíle (růžový čtvereček)
                ZvyrazniBod(pixely, CilX, CilY, PolovinaBarevnehoSpektra, 0, PolovinaBarevnehoSpektra * 2 - 1);

                Bludiste.WritePixels(new Int32Rect(0, 0, sirkaBludiste, vyskaBludiste), pixely, stride, 0);
            }

            catch (Exception ex)
            {
                _dialogService.ShowError(ex.Message);
            }
        }

        /// <summary>
        /// Metoda slouží k vykreslení barevného čtverečku o velikosti 3x3 pixely se středem v zadaných souřadnicích
        /// </summary>
        /// <param name="pixely">Pole bajtů reprezentující obrazová data bitmapy</param>
        /// <param name="stredX">X-ová souřadnice středu bodu</param>
        /// <param name="stredY">Y-ová souřadnice středu bodu</param>
        /// <param name="blue">Hodnota modrého kanálu (0-255)</param>
        /// <param name="green">Hodnota zeleného kanálu (0-255)</param>
        /// <param name="red">Hodnota červeného kanálu (0-255)</param>
        private void ZvyrazniBod(byte[] pixely, int stredX, int stredY, byte blue, byte green, byte red)
        {
            if(pixely == null)
            {
                return;
            }

            // Procházení posunu souřadnice Y vůči středu: -1 (nahoře), 0 (uprostřed), +1 (dole)
            for (int posunY = -1; posunY <= 1; posunY++)
            {
                // Procházení posunu souřadnice vůči středu: -1 (nahoře), 0 (uprostřed), +1 (dole)
                for (int posunX = -1; posunX <= 1; posunX++)
                {
                    int souradniceXPixelu = stredX + posunX;
                    int souradniceYPixelu = stredY + posunY;

                    if (souradniceXPixelu >= 0 && souradniceXPixelu < sirkaBludiste 
                        && souradniceYPixelu >= 0 && souradniceYPixelu < vyskaBludiste)
                    {
                        // Výpočet počátečního indexu pro pixel
                        int indexPixelu = stredY * stride + stredX * PocetBajtuProStride;

                        // Blue
                        pixely[indexPixelu] = blue;

                        // Green
                        pixely[indexPixelu + 1] = green;

                        // Red
                        pixely[indexPixelu + 2] = red;

                        // Alpha
                        pixely[indexPixelu + 3] = (byte)PolovinaBarevnehoSpektra * 2 - 1;
                    }
                }
            }
        }
    }
}
