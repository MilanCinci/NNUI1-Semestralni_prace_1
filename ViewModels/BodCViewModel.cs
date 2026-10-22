using NNUI1_Semestralni_prace_1.Algorithms;
using NNUI1_Semestralni_prace_1.Commands;
using NNUI1_Semestralni_prace_1.Models;
using NNUI1_Semestralni_prace_1.Perzistence;
using NNUI1_Semestralni_prace_1.Services;
using NNUI1_Semestralni_prace_1.Views;
using System;
using System.CodeDom;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Policy;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace NNUI1_Semestralni_prace_1.ViewModels
{
    /// <summary>
    /// ViewModel pro obsluhu metod pro vyřešení bodu C
    /// </summary>
    public class BodCViewModel : BaseViewModel
    {
        private const string NazevSouboruAgentPohledNahoru = "Agent_Looking_Up.png";
        private const string NazevSouboruAgentPohledDolu = "Agent_Looking_Down.png";
        private const string NazevSouboruAgentPohledVlevo = "Agent_Looking_Left.png";
        private const string NazevSouboruAgentPohledVpravo = "Agent_Looking_Right.png";
        private const string CestaKObrazkum = "Images";
        private const string VychoziZpravaStatus = "Vyberte obrázek.";
        private const string VychoziZpravaMetrika = "Faktor větvení: - | Navštíveno: - | Cena: -";

        /// <summary>
        /// Minimální povolená velikost vykreslovaného avatara agenta v pixelech
        /// </summary>
        private const double MinVelikostAgenta = 1.15;

        /// <summary>
        /// Násobitel pro zvětšení avatara agenta u malých pixelových bludišť
        /// </summary>
        private const double ZvetseniAgentaProMalaBludiste = 1.75;

        /// <summary>
        /// Násobitel pro škálování velikosti avatara agenta podle rozměru buňky u velkých bludišť
        /// </summary>
        private const double ZvetseniAgentaProVelkaBludiste = 3.25;

        /// <summary>
        /// Dělitel pro výpočet posunu středu avatara agenta vůči souřadnicím buňky (polovina velikosti)
        /// </summary>
        private const double OffsetAgenta = 2.0;

        /// <summary>
        /// Minimální poměr tmavých pixelů stěny v řádku či sloupci (60 %) nutný pro detekci obvodového rámu labyrintu
        /// </summary>
        private const double HranicePixeluObvoduLabyrintu = 0.6;

        /// <summary>
        /// Poměrná velikost okraje (25 % z každé strany) vynechaná při vzorkování středu buňky
        /// </summary>
        private const double CtvrtinaBunky = 0.25;

        /// <summary>
        /// Minimální podíl bílých pixelů (75 %) pro označení vzorkované buňky za průchozí chodbu
        /// </summary>
        private const double HraniceVzorkovanychPixelu = 0.75;

        /// <summary>
        /// Výchozí hodnota pro číselnou inicializaci souřadnic
        /// </summary>
        private const int VychoziSouradnice = 0;

        /// <summary>
        /// Minimální prodleva mezi kroky animace v milisekundách
        /// </summary>
        private const int MinRychlostAnimace = 1000;
            
        /// <summary>
        /// Maximální prodleva mezi kroky animace v milisekundách
        /// </summary>
        private const int MaxRychlostAnimace = 10;

        /// <summary>
        /// Výchozí prodleva mezi kroky animace v milisekundách
        /// </summary>
        private const int VychoziRychlostAnimace = 50;

        /// <summary>
        /// Prahová hodnota jasu RGB složky (0-255), od které je pixel považován za bílou chodbu
        /// </summary>
        private const int HraniceSvetlostiBarvy = 205;

        /// <summary>
        /// Minimální tloušťka detekované oblasti bludiště v pixelech pro platné oříznutí rámu
        /// </summary>
        private const int MinVyskaObrazku = 20;

        /// <summary>
        /// Dělitel šířky mapy určující dávkování kroků animace před překreslením uživatelského rozhraní
        /// </summary>
        private const int DavkovaniProAnimaci = 25;

        /// <summary>
        /// Maximální rozměr šířky a výšky diskrétní logické mapy pro downsampling a algoritmus
        /// </summary>
        private const int MaxRozmerBludiste = 100;

        /// <summary>
        /// Konstanta pro každý pixel, který zabírá 4 bajty v paměti (R, G, B, alpha)
        /// </summary>
        private const int PocetBajtuProStride = 4;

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
        /// Semafor pro synchronizace vláken algoritmu
        /// </summary>
        private readonly ManualResetEventSlim _pauseEvent = new(true);

        /// <summary>
        /// Seznam načtených obrázků ze souboru
        /// </summary>
        public ObservableCollection<string> SeznamObrazku { get; } = new ObservableCollection<string>();

        /// <summary>
        /// Slovník všech dostupných vyhledávacích algoritmů
        /// </summary>
        public Dictionary<TypAlgoritmu, string> DostupneAlgoritmy => Algoritmy.DostupneAlgoritmy;

        /// <summary>
        /// Všechny dostupné směry natočení v Enum SmerNatoceni
        /// </summary>
        public IEnumerable<SmerNatoceni> DostupneSmery => Enum.GetValues<SmerNatoceni>();

        /// <summary>
        /// Token pro ukončení asynchroních operací
        /// </summary>
        private CancellationTokenSource? CancelToken;

        /// <summary>
        /// Obrázek (Sprite) agenta, jak kouká nahoru
        /// </summary>
        private BitmapImage? agentPohledNahoru;

        /// <summary>
        /// Obrázek (Sprite) agenta, jak kouká vlevo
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
        /// X-ová souřadnice agenta v bludišti
        /// </summary>
        private double souradniceXAgenta = VychoziSouradnice;

        /// <summary>
        /// X-ová souřadnice agenta v bludišti
        /// </summary>
        public double SouradniceXAgenta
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
        private double souradniceYAgenta = VychoziSouradnice;

        /// <summary>
        /// Y-ová souřadnice agenta v bludišti
        /// </summary>
        public double SouradniceYAgenta
        {
            get => souradniceYAgenta;
            set
            {
                SetField(ref souradniceYAgenta, value);
            }
        }

        /// <summary>
        /// Fyzická velikost agenta v bludišti
        /// </summary>
        private double velikostAgenta = MinVelikostAgenta;

        /// <summary>
        /// Fyzická velikost agenta v bludišti
        /// </summary>
        public double VelikostAgenta
        {
            get => velikostAgenta;
            set
            {
                if (SetField(ref velikostAgenta, value))
                {
                    OnPropertyChanged(nameof(OdsazeniAgenta));
                }
            }
        }      

        /// <summary>
        /// Aktuálně vybraný obrázek bludiště
        /// </summary>
        private string vybranyObrazek = String.Empty;

        /// <summary>
        /// Aktuálně vybraný obrázek bludiště
        /// </summary>
        public string VybranyObrazek
        {
            get => vybranyObrazek;
            set
            {
                if (SetField(ref vybranyObrazek, value) && !String.IsNullOrEmpty(value))
                {
                    ZastavitAlgoritmus();
                    NactiBludiste(value);
                }
            }
        }

        /// <summary>
        /// Aktuálně vybraný vyhledávací algoritmus
        /// </summary>
        private TypAlgoritmu vybranyAlgoritmus = TypAlgoritmu.BIDI;

        /// <summary>
        /// Aktuálně vybraný vyhledávací algoritmus
        /// </summary>
        public TypAlgoritmu VybranyAlgoritmus
        {
            get => vybranyAlgoritmus;
            set
            {
                SetField(ref vybranyAlgoritmus, value);
            }
        }

        /// <summary>
        /// Aktuální rychlost kroku animace v milisekundách
        /// </summary>
        private int rychlostKrokuMs = VychoziRychlostAnimace;

        /// <summary>
        /// Aktuální rychlost kroku animace v milisekundách
        /// </summary>
        public int RychlostKrokuMs
        {
            get => rychlostKrokuMs;
            set
            {
                SetField(ref rychlostKrokuMs, Math.Clamp(value, MaxRychlostAnimace, MinRychlostAnimace));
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
        /// X-ová souřadnice cílového bodu v bludišti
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
        /// Aktuálně vybraný směr natočení agenta
        /// </summary>
        private SmerNatoceni vybranySmer = SmerNatoceni.Sever;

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
        /// Příznak udávající, zda je provádění animace algoritmu aktuálně pozastaveno
        /// </summary>
        private bool jePozastaveno;

        /// <summary>
        /// Příznak udávající, zda je provádění animace algoritmu aktuálně pozastaveno
        /// </summary>
        public bool JePozastaveno 
        { 
            get => jePozastaveno;
            set
            {
                if(SetField(ref jePozastaveno, value))
                {
                    OnPropertyChanged(nameof(LzeZaskrnoutBezAnimace));
                }
            }
        }

        /// <summary>
        /// Příznak udávající, zda výpočet algoritmu stále probíhá
        /// </summary>
        private bool _beziAlgoritmus;

        /// <summary>
        /// Příznak udávající, zda výpočet algoritmu stále probíhá
        /// </summary>
        public bool BeziAlgoritmus
        {
            get => _beziAlgoritmus;
            set
            {
                if (SetField(ref _beziAlgoritmus, value))
                {
                    OnPropertyChanged(nameof(LzeUpravovatNastaveni));
                }
            }
        }

        /// <summary>
        /// Příznak udávající, zda uživatel povolil animaci
        /// </summary>
        private bool bezAnimace;

        /// <summary>
        /// Příznak udávající, zda uživatel povolil animaci
        /// </summary>
        public bool BezAnimace
        {
            get => bezAnimace;
            set
            {
                SetField(ref bezAnimace, value);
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
        /// Zpráva s informací o analýze načteného bludiště
        /// </summary>
        private string analyzaBludiste = String.Empty;

        /// <summary>
        /// Zpráva s informací o analýze načteného bludiště
        /// </summary>
        public string AnalyzaBludiste
        { 
            get => analyzaBludiste;
            set
            {
                SetField(ref analyzaBludiste, value);
            }
        }

        /// <summary>
        /// Zpráva s informací o metrikách výsledné cesty
        /// </summary>
        private string metrikyZprava = VychoziZpravaMetrika;

        /// <summary>
        /// Zpráva s informací o metrikách výsledné cesty
        /// </summary>
        public string MetrikyZprava
        {
            get => metrikyZprava; 
            set => SetField(ref metrikyZprava, value); 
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
        /// Příznak udávající, zda je povolena editace parametrů (volba algoritmu, směru natočení, bludiště)
        /// </summary>
        public bool LzeUpravovatNastaveni => !BeziAlgoritmus;

        /// <summary>
        /// Příznak udávající, zda může uživatel změnit volbu "Bez animace"
        /// </summary>
        public bool LzeZaskrnoutBezAnimace => !JePozastaveno;

        /// <summary>
        /// Záporný posun pro vycentrování avatara agenta na plátně
        /// </summary>
        public double OdsazeniAgenta => -VelikostAgenta / OffsetAgenta;

        /// <summary>
        /// Pole samotného bludiště pro reprezentaci v kódu
        /// </summary>
        private bool[,]? pruchoziMapa;

        /// <summary>
        /// Celková šířka mapy bludiště
        /// </summary>
        private int sirkaMapy;

        /// <summary>
        /// Celková výška mapy bludiště
        /// </summary>
        private int vyskaMapy;

        /// <summary>
        /// Očištěné bludiště se správně sestavenými pixely
        /// </summary>
        private byte[]? cistePixely;

        /// <summary>
        /// Celková šířka vybraného obrázku bludiště v pixelech
        /// </summary>
        private int sirkaObrazku;

        /// <summary>
        /// Celková výška vybraného obrázku bludiště v pixelech
        /// </summary>
        private int vyskaObrazku;

        /// <summary>
        /// Celkový počet bajtů, který v paměti počítače zabírá jeden řádek obrázku
        /// </summary>
        private int stride;

        /// <summary>
        /// X-ová souřadnice levého horního rohu obrázku bludiště
        /// </summary>
        private int souradniceXLevehoHornihoRohu;

        /// <summary>
        /// Y-ová souřadnice levého horního rohu obrázku bludiště
        /// </summary>
        private int souradniceYLevehoHornihoRohu;

        /// <summary>
        /// Celková šířka bludiště
        /// </summary>
        private int sirkaBludiste;

        /// <summary>
        /// Celková výška bludiště
        /// </summary>
        private int vyskaBludiste;

        /// <summary>
        /// Šířka buňky mapy bludiště
        /// </summary>
        private double sirkaBunky;

        /// <summary>
        /// Výška buňky mapy bludiště
        /// </summary>
        private double vyskaBunky;

        /* Jednotlivé obslužné příkazy (commands) */
        public ICommand SpustitCommand { get; }
        public ICommand PozastavitCommand { get; }
        public ICommand ZastavitCommand { get; }
        public ICommand ObnovitSeznamCommand { get; }

        /// <summary>
        /// Parametrický konstruktor pro inicializaci ViewModelu
        /// </summary>
        /// <param name="dialogService">Služba pro správu dialogů</param>
        public BodCViewModel(IDialogService dialogService)
        {
            _dialogService = dialogService;

            SpustitCommand = new RelayCommand(async _ => await SpustHledaniAsync(), _ => !BeziAlgoritmus);
            PozastavitCommand = new RelayCommand(_ => PrepniPauzu(), _ => BeziAlgoritmus && !BezAnimace);
            ZastavitCommand = new RelayCommand(_ => ZastavitAlgoritmus(), _ => BeziAlgoritmus && !BezAnimace);
            ObnovitSeznamCommand = new RelayCommand(_ => NactiSeznamSouboru(), _ => !BeziAlgoritmus);

            NactiAvatary();
            AktualizujAvatara(VybranySmer);
            NactiSeznamSouboru();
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

            catch (Exception ex)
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
        private void NactiSeznamSouboru()
        {
            try
            {
                SeznamObrazku.Clear();
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string imagesDir = Path.Combine(baseDir, CestaKObrazkum);
                List<string> slozky = new List<string>
            {
                baseDir,
                imagesDir
            };
                List<string> pripony = new List<string>
            {
                "*.png",
                "*.jpg",
                "*.jpeg",
                "*.bmp"
            };
                HashSet<string> nalezeneSoubory = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                foreach (string slozka in slozky)
                {
                    if (Directory.Exists(slozka))
                    {
                        foreach (string pripona in pripony)
                        {
                            foreach (string cestaKSouboru in Directory.GetFiles(slozka, pripona))
                            {
                                string soubor = Path.GetFileName(cestaKSouboru);
                                if (!soubor.StartsWith("Agent_", StringComparison.OrdinalIgnoreCase))
                                {
                                    nalezeneSoubory.Add(soubor);
                                }
                            }
                        }
                    }
                }

                foreach (string soubor in nalezeneSoubory.OrderBy(nazev => nazev))
                {
                    SeznamObrazku.Add(soubor);
                }

                if (SeznamObrazku.Count > 0 && String.IsNullOrEmpty(VybranyObrazek))
                {
                    VybranyObrazek = SeznamObrazku.First();
                }
            }

            catch (Exception ex)
            {
                _dialogService.ShowError(ex.Message);
            }
        }

        /// <summary>
        /// Metoda slouží k zjištění, zda je načtený pixel bludiště barevná stěna nebo bílá chodba
        /// </summary>
        /// <param name="blue">Hodnota modrého kanálu (0-255)</param>
        /// <param name="green">Hodnota zeleného kanálu (0-255)</param>
        /// <param name="red">Hodnota červeného kanálu (0-255)</param>
        /// <returns>Vrací true, pokud pixel je bílá chodba jinak false</returns>
        private static bool JePixelBilaChodbaVBludisti(byte blue, byte green, byte red)
        {
            if (blue < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(blue), $"Hodnota barevného kanálu {nameof(blue)} je menší než 0!");
            }

            if (green < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(green), $"Hodnota barevného kanálu {nameof(green)} je menší než 0!");
            }

            if (red < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(red), $"Hodnota barevného kanálu {nameof(red)} je menší než 0");
            }

            return blue >= HraniceSvetlostiBarvy && green >= HraniceSvetlostiBarvy && red >= HraniceSvetlostiBarvy;
        }

        /// <summary>
        /// Metoda slouží k načtení bludiště ze souboru na WriteableBitmap
        /// </summary>
        /// <param name="soubor">Název souboru</param>
        private void NactiBludiste(string soubor)
        {
            try
            {
                BitmapImage? obrazek = SpravaSouboru.NactiObrazek(soubor);
                if (obrazek == null)
                {
                    throw new NullReferenceException($"Obrázek s názvem {soubor} neexistuje!");
                }

                // Standardizace formátu pixelů na Bgra32(Blue, Green, Red, Alpha)
                FormatConvertedBitmap bgra = new FormatConvertedBitmap(obrazek, PixelFormats.Bgra32, null, 0);

                sirkaObrazku = bgra.PixelWidth;
                vyskaObrazku = bgra.PixelHeight;

                // Určení šířky jednoho řádku v bajtech v paměti 
                stride = sirkaObrazku * PocetBajtuProStride;

                // Uložení celého očištěného obrázku
                cistePixely = new byte[vyskaObrazku * stride];
                bgra.CopyPixels(cistePixely, stride, 0);

                // Pokud je obrázek do 100 x 100 px, považujeme ho za čisté pixelové bludiště (1 pixel = 1 buňka)
                bool jeMapaMala = sirkaObrazku <= MaxRozmerBludiste && vyskaObrazku <= MaxRozmerBludiste;
                int souradniceX0 = 0;
                int souradniceY0 = 0;
                int souradniceX1 = sirkaObrazku - 1;
                int souradniceY1 = vyskaObrazku - 1;

                // Pokud je mapa bludiště velká, tak se oříznou bílé okraje a další okolní objekty
                if (!jeMapaMala)
                {
                    NajdiOblastBludiste(cistePixely, sirkaObrazku, vyskaObrazku, stride, out souradniceX0, out souradniceY0, out souradniceX1, out souradniceY1);
                }

                souradniceXLevehoHornihoRohu = souradniceX0;
                souradniceYLevehoHornihoRohu = souradniceY0;
                sirkaBludiste = Math.Abs(souradniceX1 - souradniceX0) + 1;
                vyskaBludiste = Math.Abs(souradniceY1 - souradniceY0) + 1;

                if (jeMapaMala)
                {
                    sirkaMapy = sirkaObrazku;
                    vyskaMapy = vyskaObrazku;

                    // Matice průchodnosti
                    pruchoziMapa = new bool[sirkaMapy, vyskaMapy];

                    for (int y = 0; y < vyskaMapy; y++)
                    {
                        for (int x = 0; x < sirkaMapy; x++)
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
                }

                else
                {
                    // Krok určuje, kolik pixelů na šířku/výšku bude tvořit jednu logickou buňku
                    int krok = (int)Math.Ceiling(Math.Max(sirkaBludiste, vyskaBludiste) / (double)MaxRozmerBludiste);
                    if (krok < 1)
                    {
                        krok = 1;
                    }

                    sirkaMapy = (int)Math.Ceiling(sirkaBludiste / (double)krok);
                    vyskaMapy = (int)Math.Ceiling(vyskaBludiste / (double)krok);
                    pruchoziMapa = new bool[sirkaMapy, vyskaMapy];

                    sirkaBunky = sirkaBludiste / (double)sirkaMapy;
                    vyskaBunky = vyskaBludiste / (double)vyskaMapy;

                    for (int mapaSouradniceY = 0; mapaSouradniceY < vyskaMapy; mapaSouradniceY++)
                    {
                        for (int mapaSouradniceX = 0; mapaSouradniceX < sirkaMapy; mapaSouradniceX++)
                        {
                            // Výpočet středu dané buňky v pixelech obrázku
                            double stredX = souradniceXLevehoHornihoRohu + (mapaSouradniceX + 0.5) * sirkaBunky;
                            double stredY = souradniceYLevehoHornihoRohu + (mapaSouradniceY + 0.5) * vyskaBunky;

                            // Vzorkování pro střed buňky
                            int zacX = Math.Max(souradniceXLevehoHornihoRohu, (int)Math.Floor(stredX - sirkaBunky * CtvrtinaBunky));
                            int konecX = Math.Min(souradniceXLevehoHornihoRohu + sirkaBludiste, (int)Math.Ceiling(stredX + sirkaBunky * CtvrtinaBunky));
                            int zacY = Math.Max(souradniceYLevehoHornihoRohu, (int)Math.Floor(stredY - vyskaBunky * CtvrtinaBunky));
                            int konecY = Math.Min(souradniceYLevehoHornihoRohu + vyskaBludiste, (int)Math.Ceiling(stredY + vyskaBunky * CtvrtinaBunky));

                            int bilePixely = 0;
                            int celkemPixelu = 0;
                            for (int pixelSouradniceY = zacY; pixelSouradniceY < konecY; pixelSouradniceY++)
                            {
                                for (int pixelSouradniceX = zacX; pixelSouradniceX < konecX; pixelSouradniceX++)
                                {
                                    // Výpočet počátečního indexu pro pixel
                                    int indexPixelu = pixelSouradniceY * stride + pixelSouradniceX * PocetBajtuProStride;

                                    // Načtení barevných složek (ve formátu Bgr32)
                                    byte blue = cistePixely[indexPixelu];
                                    byte green = cistePixely[indexPixelu + 1];
                                    byte red = cistePixely[indexPixelu + 2];

                                    if (JePixelBilaChodbaVBludisti(blue, green, red))
                                    {
                                        bilePixely++;
                                    }

                                    celkemPixelu++;
                                }
                            }

                            // Buňka je považována za průchozí chodbu, pokud alespoň 75 % vzorkovaných pixelů bylo bílých
                            pruchoziMapa[mapaSouradniceX, mapaSouradniceY] = celkemPixelu > 0 && (bilePixely / (double)celkemPixelu >= HraniceVzorkovanychPixelu);
                        }
                    }
                }

                sirkaBunky = sirkaBludiste / (double)sirkaMapy;
                vyskaBunky = vyskaBludiste / (double)vyskaMapy;

                // Dynamická velikost agenta podle rozměrů chodby/buňky
                double minRozmerBunky = Math.Min(sirkaBunky, vyskaBunky);
                if (jeMapaMala)
                {
                    VelikostAgenta = Math.Max(1.0, minRozmerBunky * ZvetseniAgentaProMalaBludiste);
                }

                else
                {
                    VelikostAgenta = minRozmerBunky * ZvetseniAgentaProVelkaBludiste;
                }

                AnalyzaBludiste = $"Bludiště: {sirkaMapy} × {vyskaMapy} (X x Y)\nObrázek: {sirkaObrazku} × {vyskaObrazku} (px)";

                Bludiste = new WriteableBitmap(bgra);
                StatusZprava = $"Načteno: {soubor} (Mapa {sirkaMapy}x{vyskaMapy}).";

                // Nalezení výchozího startu/cíle a jejich zobrazení v bludišti
                NajdiVychoziBody();
                PrekresliBody();
            }

            catch (Exception ex)
            {
                _dialogService.ShowError(ex.Message);
            }
        }

        /// <summary>
        /// Metoda slouží k automatické detekci rámu bludiště v obrázku.
        /// Vyhledává vodorovné a svislé linie stěn s vysokou hustotou tmavých pixelů
        /// </summary>
        /// <param name="pixely">Pole bajtů reprezentující obrazová data bitmapy</param>
        /// <param name="sirka">Celková šířka obrázku v pixelech</param>
        /// <param name="vyska">Celková výška obrázku v pixelech</param>
        /// <param name="stride">Délka jednoho řádku obrázku v bajtech</param>
        /// <param name="souradniceX0">Výstupní X-ová souřadnice levého okraje bludiště</param>
        /// <param name="souradniceY0">Výstupní Y-ová souřadnice horního okraje bludiště</param>
        /// <param name="souradniceX1">Výstupní X-ová souřadnice pravého okraje bludiště</param>
        /// <param name="souradniceY1">Výstupní Y-ová souřadnice dolního okraje bludiště</param>
        private static void NajdiOblastBludiste(byte[] pixely, int sirka, int vyska, int stride,
            out int souradniceX0, out int souradniceY0, out int souradniceX1, out int souradniceY1)
        {
            souradniceX0 = souradniceY0 = 0; 
            souradniceX1 = sirka - 1; 
            souradniceY1 = vyska - 1;
            int horni = -1;
            int dolni = -1;

            // Hledání horní a dolní hranice labyrintu (skenování po řádcích)
            for (int y = 0; y < vyska; y++)
            {
                int pocetSten = 0;

                for (int x = 0; x < sirka; x++)
                {
                    // Výpočet počátečního indexu pro pixel
                    int indexPixelu = y * stride + x * PocetBajtuProStride;

                    // Načtení barevných složek (ve formátu Bgr32)
                    byte blue = pixely[indexPixelu];
                    byte green = pixely[indexPixelu + 1];
                    byte red = pixely[indexPixelu + 2];

                    // Testování, zda pixel není bílá chodba
                    if (!JePixelBilaChodbaVBludisti(blue, green, red))
                    {
                        pocetSten++;
                    }
                }

                // Pokud je na řádku alespoň 60 % pixelů stěna, jde o obvodovou zeď labyrintu
                if (pocetSten >= sirka * HranicePixeluObvoduLabyrintu)
                {
                    // První nalezený řádek je horní hrana rámu
                    if (horni == -1)
                    {
                        horni = y;
                    }

                    // Poslední nalezený řádek tvoří dolní hranu rámu
                    dolni = y;
                }
            }

            // Pokud se nenašel rám nebo je výška menší než 20 px, ponechá se původní obrázek
            if (horni == -1 || Math.Abs(dolni - horni) < MinVyskaObrazku)
            {
                return;
            }

            int levy = -1;
            int pravy = -1;
            int vyskaOblasti = Math.Abs(dolni - horni) + 1;

            // Hledání levé a pravé hranice labyrintu (skenování po sloupcích)
            for (int x = 0; x < sirka; x++)
            {
                int pocetSten = 0;

                for (int y = horni; y <= dolni; y++)
                {
                    // Výpočet počátečního indexu pro pixel
                    int indexPixelu = y * stride + x * PocetBajtuProStride;

                    // Načtení barevných složek (ve formátu Bgr32)
                    byte blue = pixely[indexPixelu];
                    byte green = pixely[indexPixelu + 1];
                    byte red = pixely[indexPixelu + 2];

                    // Testování, zda pixel není bílá chodba
                    if (!JePixelBilaChodbaVBludisti(blue, green, red))
                    {
                        pocetSten++;
                    }
                }

                // Pokud je na řádku alespoň 60 % pixelů stěna, jde o obvodovou zeď labyrintu
                if (pocetSten >= vyskaOblasti * HranicePixeluObvoduLabyrintu)
                {
                    // První nalezený sloupec je levý okraj rámu
                    if (levy == -1)
                    {
                        levy = x;
                    }

                    // Poslední nalezený sloupec je pravý okraj rámu
                    pravy = x;
                }
            }

            // Pokud se nenašel rám nebo je výška menší než 20 px, ponechá se původní obrázek
            if (levy == -1 || Math.Abs(pravy - levy) < MinVyskaObrazku)
            {
                return;
            }

            souradniceX0 = levy;
            souradniceY0 = horni;
            souradniceX1 = pravy;
            souradniceY1 = dolni;
        }

        /// <summary>
        /// Metoda slouží k převodu logické souřadnice buňky v mapě bludiště
        /// na pixelové souřadnice [X, Y] v původním obrázku bludiště
        /// </summary>
        /// <param name="mapaSouradniceX">Sloupec buňky v mapě (0 až sirkaMapy - 1)</param>
        /// <param name="mapaSouradniceY">Řádek buňky v mapě (0 až vyskaMapy - 1)</param>
        /// <returns>Vrací bod udávající střed buňky v pixelech původního obrázku</returns>
        public Point PrevedPoziciBunkyNaPixely(int mapaSouradniceX, int mapaSouradniceY)
        {
            double pixelSouradniceX = souradniceXLevehoHornihoRohu + (mapaSouradniceX + 0.5) * sirkaBunky;
            double pixelSouradniceY = souradniceYLevehoHornihoRohu + (mapaSouradniceY + 0.5) * vyskaBunky;
            return new Point(pixelSouradniceX, pixelSouradniceY);
        }

        /// <summary>
        /// Metoda slouží k převodu pixelové souřadnice z obrázku [X, Y]
        /// na odpovídající souřadnice buňky mapy bludiště
        /// </summary>
        /// <param name="pixelSouradniceX">Fyzická X-ová souřadnice v pixelech obrázku</param>
        /// <param name="pixelSouradniceY">Fyzická Y-ová souřadnice v pixelech obrázku</param>
        /// <param name="mapaSouradniceX">Výstupní sloupec buňky v mapě (-1 při neúspěchu)</param>
        /// <param name="mapaSouradniceY">Výstupní řádek buňky v mapě (-1 při neúspěchu)</param>
        /// <returns>Vrací true, pokud bod leží uvnitř platné oblasti bludiště, jinak false</returns>
        public bool PrevedPixelNaMapu(double pixelSouradniceX, double pixelSouradniceY, out int mapaSouradniceX, out int mapaSouradniceY)
        {
            mapaSouradniceX = -1;
            mapaSouradniceY = -1;

            if (pruchoziMapa == null || sirkaBludiste <= 0 || vyskaBludiste <= 0)
            {
                return false;
            }

            // Kontrola, zda pixel neleží mimo detekovaný rám bludiště
            if (pixelSouradniceX < souradniceXLevehoHornihoRohu || pixelSouradniceY < souradniceYLevehoHornihoRohu ||
                pixelSouradniceX >= souradniceXLevehoHornihoRohu + sirkaBludiste ||
                pixelSouradniceY >= souradniceYLevehoHornihoRohu + vyskaBludiste)
            {
                return false;
            }

            mapaSouradniceX = (int)((pixelSouradniceX - souradniceXLevehoHornihoRohu) / sirkaBludiste * sirkaMapy);
            mapaSouradniceY = (int)((pixelSouradniceY - souradniceYLevehoHornihoRohu) / vyskaBludiste * vyskaMapy);

            return mapaSouradniceX >= 0 && mapaSouradniceX < sirkaMapy && mapaSouradniceY >= 0 && mapaSouradniceY < vyskaMapy;
        }

        /// <summary>
        /// <para>Metoda slouží k automatické detekci vhodného startovní a cílového bodu v bludišti.</para>
        /// Hledá první bílou průchozí buňku shora (start) a zespodu (cíl).
        /// Zároveň nastaví souřadnice avatara na výchozí startovní pozici
        /// </summary>
        private void NajdiVychoziBody()
        {
            if (pruchoziMapa == null)
            {
                return;
            }

            bool startNalezen = false;
            for (int y = 0; y < vyskaMapy && !startNalezen; y++)
            {
                for (int x = 0; x < sirkaMapy; x++)
                {
                    if (pruchoziMapa[x, y])
                    {
                        StartX = x;
                        StartY = y;
                        Point bod = PrevedPoziciBunkyNaPixely(x, y);
                        SouradniceXAgenta = bod.X;
                        SouradniceYAgenta = bod.Y;
                        startNalezen = true;
                        break;
                    }
                }
            }

            bool cilNalezen = false;
            for (int y = vyskaMapy - 1; y >= 0 && !cilNalezen; y--)
            {
                for (int x = sirkaMapy - 1; x >= 0; x--)
                {
                    if (pruchoziMapa[x, y])
                    {
                        CilX = x;
                        CilY = y;
                        cilNalezen = true;
                        break;
                    }
                }
            }
        }

        /// <summary>
        /// Metoda slouží ke spuštění asynchronního hledání v bludišti
        /// </summary>
        /// <returns>Vrací Task</returns>
        /// <exception cref="ArgumentOutOfRangeException">Výjimka se vystaví, pokud jsou hodnoty v neplatném rozsahu</exception>
        private async Task SpustHledaniAsync()
        {
            if (JePozastaveno)
            {
                _pauseEvent.Set();
                JePozastaveno = false;
                return;
            }

            if (pruchoziMapa == null || cistePixely == null || Bludiste == null)
            {
                return;
            }

            // Ověření, zda zadané body leží uvnitř platných mezí matice a zda neleží ve stěně
            if (StartX < 0 || StartX >= sirkaMapy || StartY < 0 || StartY >= vyskaMapy || !pruchoziMapa[StartX, StartY] ||
                CilX < 0 || CilX >= sirkaMapy || CilY < 0 || CilY >= vyskaMapy || !pruchoziMapa[CilX, CilY])
            {
                StatusZprava = "Chyba: Start nebo Cíl leží ve zdi!";
                _dialogService.ShowWarning("Start nebo cíl leží ve stěně nebo mimo oblast bludiště, hledání cesty nemhohlo být spuštěno!!");
                return;
            }

            BeziAlgoritmus = true;
            JePozastaveno = false;
            _pauseEvent.Set();
            CancelToken = new CancellationTokenSource();

            // Kopie původního obrázku pro čisté překreslení
            byte[] pixely = (byte[])cistePixely.Clone();

            Point poziceStart = PrevedPoziciBunkyNaPixely(StartX, StartY);
            SouradniceXAgenta = poziceStart.X;
            SouradniceYAgenta = poziceStart.Y;
            AktualizujAvatara(VybranySmer);

            CekaciDialogView? cekaciDialog = null;
            if (BezAnimace)
            {
                cekaciDialog = new CekaciDialogView 
                { 
                    Owner = Application.Current.MainWindow 
                };

                cekaciDialog.Show();
            }

            try
            {
                Agent agent = new Agent(StartX, StartY, null, VybranySmer);
                AgentAktualniAvatar = null;
                IVyhledavaciAlgoritmus algoritmus = NastavVyhledavaciAlgoritmus(VybranyAlgoritmus);
                
                int pocitadloKroku = 0;

                // UI nepřekreslujeme po každé buňce, ale po dávkách. Lepší optimalizace rychlosti
                int krokAnimace = Math.Max(1, sirkaMapy / DavkovaniProAnimaci);

                // Výpočet cesty na vedlejším vlákně než je UI
                VysledekHledani vysledek = await Task.Run(async () =>
                {
                    // Spuštění asynchronního vyhledávání s předáním callbacku pro animaci
                    return await algoritmus.NajdiCestuAsync(agent, CilX, CilY, async pozice =>
                    {
                        // Pokud uživatel zaškrtnul "Bez animace", tak se přeskočí celý callback animace
                        if (BezAnimace)
                        {
                            return;
                        }

                        // Modrá barva – prohledaný prostor (BGR: B=255, G=0, R=0)
                        ObarviOblastBunek(pixely, pozice.X, pozice.Y, 0, 255, 0, 0);

                        pocitadloKroku++;

                        // Překreslení do UI pouze jednou za definovaný počet kroků
                        if (pocitadloKroku % krokAnimace == 0)
                        {
                            await Application.Current.Dispatcher.InvokeAsync(() =>
                            {
                                Bludiste.WritePixels(new Int32Rect(0, 0, sirkaObrazku, vyskaObrazku), pixely, stride, 0);
                                Point bod = PrevedPoziciBunkyNaPixely(pozice.X, pozice.Y);
                                SouradniceXAgenta = bod.X;
                                SouradniceYAgenta = bod.Y;
                            });

                            // Umělá prodleva pro viditelnost animace, reagující na token zrušení
                            await Task.Delay(RychlostKrokuMs, CancelToken.Token);
                        }
                    }, CancelToken.Token, _pauseEvent);
                });

                // Dokreslení výsledků na pozadí po dokončení algoritmu
                await Task.Run(() =>
                {
                    // Při běhu "Bez animace" se dodatečně obarví všechny prozkoumané pozice
                    if (BezAnimace && vysledek.ProhledanePozice != null)
                    {
                        foreach ((int x, int y) pozice in vysledek.ProhledanePozice)
                        {
                            // Modrá barva – prohledaný prostor (BGR: B=255, G=0, R=0)
                            ObarviOblastBunek(pixely, pozice.x, pozice.y, 0, 255, 0, 0);
                        }
                    }

                    // Pokud cesta existuje, obarví se
                    if (vysledek.Cesta != null && vysledek.Cesta.Count > 0)
                    {
                        // U větších bludišť se použije poloměr 1 pro tlustší a lépe viditelnou linku, jinak poloměr 0
                        int polomerCesty = 1;
                        if(sirkaObrazku <= MaxRozmerBludiste && vyskaObrazku <= MaxRozmerBludiste)
                        {
                            polomerCesty = 0;
                        }

                        foreach (Agent krok in vysledek.Cesta)
                        {
                            // Červená barva – výsledná cesta (BGR: B=0, G=0, R=255)
                            ObarviOblastBunek(pixely, krok.SouradniceX, krok.SouradniceY, polomerCesty, 45, 45, 255);
                        }
                    }
                });

                // Finální zápis upravených pixelů do bitmapy na obrazovce
                Bludiste.WritePixels(new Int32Rect(0, 0, sirkaObrazku, vyskaObrazku), pixely, stride, 0);

                cekaciDialog?.ZavriDialog();
                cekaciDialog = null;

                // Zobrazení nalezeného řešení a metrik
                if (vysledek.Cesta != null && vysledek.Cesta.Count > 0)
                {
                    Agent cilovyAgent = vysledek.Cesta[^1];
                    Point bod = PrevedPoziciBunkyNaPixely(cilovyAgent.SouradniceX, cilovyAgent.SouradniceY);
                    SouradniceXAgenta = bod.X;
                    SouradniceYAgenta = bod.Y;
                    AktualizujAvatara(cilovyAgent.AktualniSmerNatoceni);

                    StatusZprava = "Cesta byla úspěšně nalezena!";
                }

                else
                {
                    StatusZprava = "Cesta nebyla nalezena!";
                }

                MetrikyZprava = $"Faktor větvení: {vysledek.EfektivniFaktorVetveni:F4} | Navštíveno: {vysledek.PocetNavstivenychUzlu} | Cena cesty: {vysledek.CelkovaCena}";
            }

            catch (OperationCanceledException)
            {
                cekaciDialog?.ZavriDialog();
                StatusZprava = "Hledání bylo zastaveno uživatelem.";
            }

            catch (Exception ex)
            {
                cekaciDialog?.ZavriDialog();
                StatusZprava = "Při vyhledávání cesty došlo k chybě!";
                _dialogService.ShowError($"Chyba při běhu algoritmu: {ex.Message}");
            }

            finally
            {
                cekaciDialog?.ZavriDialog();
                BeziAlgoritmus = false;
                JePozastaveno = false;

                /* Okamžité obnovení stavu tlačítek v UI
                 * 
                 * Zabránění případu, kdy uživatel zaškrtnul "Bez animace" a tlačítko Najdi cestu
                 * se znovu neobnovilo na IsEnabled=true
                 * 
                 */
                CommandManager.InvalidateRequerySuggested();
            }
        }

        /// <summary>
        /// Metoda slouží k přepínání stavu pozastavení běžícího algoritmu (Pauza / Pokračovat)
        /// </summary>
        private void PrepniPauzu()
        {
            if (!JePozastaveno)
            {
                // Blokování vlákna algoritmu
                _pauseEvent.Reset();
                JePozastaveno = true;
                StatusZprava = "Algoritmus byl pozastaven.";
            }

            else
            {
                // Odblokování pozastaveného vlákna algoritmu
                _pauseEvent.Set();
                JePozastaveno = false;
                StatusZprava = "Algoritmus pokračuje...";
            }
        }

        /// <summary>
        /// Metoda slouží k okamžitému přerušení a ukončehí prováděného výpočtu
        /// </summary>
        private void ZastavitAlgoritmus()
        {
            // Požadavek na zrušení asynchronní operace
            CancelToken?.Cancel();

            // Odblokování případné pauzy, aby vlákno zachytilo CancelToken
            _pauseEvent.Set();

            BeziAlgoritmus = false;
            JePozastaveno = false;
        }

        /// <summary>
        /// Metoda slouží k nastavení počátečního bodu v bludišti podle zvolených souřadnic
        /// </summary>
        /// <param name="mapaSouradniceX">X-ová souřadnice buňky v mapě (0 až sirkaMapy - 1)</param>
        /// <param name="mapaSouradniceY">Y-ová souřadnice buňky v mapě (0 až vyskaMapy - 1)</param>
        public void NastavStart(int mapaSouradniceX, int mapaSouradniceY)
        {
            if (BeziAlgoritmus || pruchoziMapa == null)
            {
                return;
            }

            try
            {
                if (mapaSouradniceX < 0 || mapaSouradniceX >= sirkaMapy || mapaSouradniceY < 0 || mapaSouradniceY >= vyskaMapy ||
                        !pruchoziMapa[mapaSouradniceX, mapaSouradniceY])
                {
                    StatusZprava = $"Pozice [{mapaSouradniceX},{mapaSouradniceY}] je stěna nebo leží mimo bludiště!";
                    _dialogService.ShowInfo(StatusZprava);
                    return;
                }

                StartX = mapaSouradniceX;
                StartY = mapaSouradniceY;
                Point bod = PrevedPoziciBunkyNaPixely(mapaSouradniceX, mapaSouradniceY);
                SouradniceXAgenta = bod.X;
                SouradniceYAgenta = bod.Y;
                StatusZprava = $"Start nastaven na: [{mapaSouradniceX}, {mapaSouradniceY}]";

                AktualizujAvatara(VybranySmer);
                PrekresliBody();
            }

            catch (Exception ex)
            {
                _dialogService.ShowError(ex.Message);
            }
        }

        /// <summary>
        /// Metoda slouží k nastavení cílového bodu v bludišti podle zvolených souřadnic
        /// </summary>
        /// <param name="mapaSouradniceX">X-ová souřadnice buňky v mapě (0 až sirkaMapy - 1)</param>
        /// <param name="mapaSouradniceY">Y-ová souřadnice buňky v mapě (0 až vyskaMapy - 1)</param>
        public void NastavCil(int mapaSouradniceX, int mapaSouradniceY)
        {
            if (BeziAlgoritmus || pruchoziMapa == null)
            {
                return;
            }

            try
            {
                if (mapaSouradniceX < 0 || mapaSouradniceX >= sirkaMapy || mapaSouradniceY < 0 || mapaSouradniceY >= vyskaMapy ||
                        !pruchoziMapa[mapaSouradniceX, mapaSouradniceY])
                {
                    StatusZprava = $"Pozice [{mapaSouradniceX},{mapaSouradniceY}] je stěna nebo leží mimo bludiště!";
                    _dialogService.ShowInfo(StatusZprava);
                    return;
                }

                CilX = mapaSouradniceX;
                CilY = mapaSouradniceY;

                StatusZprava = $"Cíl nastaven na: [{mapaSouradniceX}, {mapaSouradniceY}]";
                PrekresliBody();
            }

            catch (Exception ex)
            {
                _dialogService.ShowError(ex.Message);
            }
        }

        /// <summary>
        /// Metoda slouží k nastavení vyhledávacího algoritmu
        /// </summary>
        /// <param name="typAlgoritmu">Typ algoritmu, který chceme použít</param>
        /// <returns>Vrací konkrétní typ vyhledávacího algoritmu</returns>
        /// <exception cref="NullReferenceException">Výjimka se vystaví, pokud mapa bludiště je NULL</exception>
        /// <exception cref="ArgumentOutOfRangeException">Výjimka se vystaví, pokud je zadaný typ algoritmu neplatný</exception>
        private IVyhledavaciAlgoritmus NastavVyhledavaciAlgoritmus(TypAlgoritmu typAlgoritmu)
        {
            if(pruchoziMapa == null)
            {
                throw new NullReferenceException(nameof(pruchoziMapa));
            }
            
            IVyhledavaciAlgoritmus algoritmus;

            switch (VybranyAlgoritmus)
            {
                case TypAlgoritmu.AStar:
                    algoritmus = new AlgoritmusAStar(pruchoziMapa);
                    break;

                case TypAlgoritmu.BIDI:
                    algoritmus = new AlgoritmusBIDI(pruchoziMapa);
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(VybranyAlgoritmus), $"Neplatný algoritmus: {VybranyAlgoritmus} !");
            }

            return algoritmus;
        }

        /// <summary>
        /// Metoda slouží k vykreslení počátečního a cílového bodu v bludišti
        /// </summary>
        private void PrekresliBody()
        {
            if (cistePixely == null || Bludiste == null)
            {
                return;
            }

            try
            {
                byte[] pixely = (byte[])cistePixely.Clone();

                // Zvýraznění startu (zelený čtvereček)
                ObarviOblastBunek(pixely, StartX, StartY, 0, 0, 200, 0);

                // Zvýraznění cíle (růžový čtvereček)
                ObarviOblastBunek(pixely, CilX, CilY, 0, 128, 0, 255);

                Bludiste.WritePixels(new Int32Rect(0, 0, sirkaObrazku, vyskaObrazku), pixely, stride, 0);
            }

            catch (Exception ex)
            {
                _dialogService.ShowError(ex.Message);
            }
        }

        /// <summary>
        /// Metoda slouží k obarvení zadané buňky nebo její okolí (definované poloměrem)
        /// </summary>
        /// <param name="pixely">Pole bajtů reprezentující obrazová data bitmapy</param>
        /// <param name="stredMapaX">X-ová souřadnice středové buňky v mapě bludiště</param>
        /// <param name="stredMapaY">Y-ová souřadnice středové buňky v mapě bludiště</param>
        /// <param name="polomer">Poloměr v buňkách</param>
        /// <param name="blue">Hodnota modrého kanálu (0-255)</param>
        /// <param name="green">Hodnota zeleného kanálu (0-255)</param>
        /// <param name="red">Hodnota červeného kanálu (0-255)</param>
        private void ObarviOblastBunek(byte[] pixely, int stredMapaX, int stredMapaY, int polomer, byte blue, byte green, byte red)
        {
            if(cistePixely == null)
            {
                return;
            }

            // Vymezení rozsahu buněk v mapě podle zadaného poloměru
            int minMapaSouradniceX = Math.Max(0, stredMapaX - polomer);
            int maxMapaSouradniceX = Math.Min(sirkaMapy - 1, stredMapaX + polomer);
            int minMapaSouradniceY = Math.Max(0, stredMapaY - polomer);
            int maxMapaSouradniceY = Math.Min(vyskaMapy - 1, stredMapaY + polomer);

            // Přepočet souřadnic buněk na rozsah pixelů v původním obrázku
            int zacX = souradniceXLevehoHornihoRohu + (int)Math.Floor(minMapaSouradniceX * sirkaBunky);
            int konecX = Math.Min(souradniceXLevehoHornihoRohu + sirkaBludiste, souradniceXLevehoHornihoRohu + (int)Math.Floor((maxMapaSouradniceX + 1) * sirkaBunky));
            int zacY = souradniceYLevehoHornihoRohu + (int)Math.Floor(minMapaSouradniceY * vyskaBunky);
            int konecY = Math.Min(souradniceYLevehoHornihoRohu + vyskaBludiste, souradniceYLevehoHornihoRohu + (int)Math.Floor((maxMapaSouradniceY + 1) * vyskaBunky));

            // Procházení obdélníkového bloku pixelů odpovídajícího vybraným buňkám
            for (int pixelSouradniceY = zacY; pixelSouradniceY < konecY; pixelSouradniceY++)
            {
                for (int pixelSouradniceX = zacX; pixelSouradniceX < konecX; pixelSouradniceX++)
                {
                    // Výpočet počátečního indexu pro pixel
                    int indexPixelu = pixelSouradniceY * stride + pixelSouradniceX * PocetBajtuProStride;

                    // Načtení barevných složek (ve formátu Bgr32)
                    byte blueAktualniBunky = cistePixely[indexPixelu];
                    byte greenAktualniBunky = cistePixely[indexPixelu + 1];
                    byte redAktualniBunky = cistePixely[indexPixelu + 2];
                
                    if (JePixelBilaChodbaVBludisti(blueAktualniBunky, greenAktualniBunky, redAktualniBunky))
                    {
                        pixely[indexPixelu] = blue;
                        pixely[indexPixelu + 1] = green;
                        pixely[indexPixelu + 2] = red;
                    }
                }
            }
        }
    }
}