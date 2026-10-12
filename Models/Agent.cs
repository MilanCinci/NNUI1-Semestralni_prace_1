using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;

namespace NNUI1_Semestralni_prace_1.Models
{
    /// <summary>
    /// Modelová třída pro reprezentaci entity v bludišti
    /// </summary>
    public class Agent
    {
        /// <summary>
        /// Konstanta pro určení, o kolik kroků se může agent posouvat
        /// </summary>
        private const int PocetKroku = 1;     

        /// <summary>
        /// X-ová souřadnice agenta
        /// </summary>
        public int SouradniceX { get; set; }

        /// <summary>
        /// Y-ová souřadnice agenta
        /// </summary>
        public int SouradniceY { get; set; }

        /// <summary>
        /// Obrázek pro grafickou reprezentaci agenta
        /// </summary>
        public Image? Avatar { get; set; }

        /// <summary>
        /// Aktuální směr natočení agenta (Sever, Jih, Východ, Západ)
        /// </summary>
        public SmerNatoceni AktualniSmerNatoceni { get; set; }

        /// <summary>
        /// Bezparametrický konstruktor pro inicializaci objektu
        /// </summary>
        public Agent() { }

        /// <summary>
        /// Parametrický konstruktor pro inicializaci objektu
        /// </summary>
        /// <param name="souradniceX">X-ová souřadnice agenta</param>
        /// <param name="souradniceY">Y-ová souřadnice agenta</param>
        /// <param name="avatar">Obrázek agenta</param>
        /// <param name="smerNatoceni">Aktuální směr natočení agenta</param>
        public Agent(int souradniceX, int souradniceY, Image? avatar, SmerNatoceni smerNatoceni)
        {
            SouradniceX = souradniceX;
            SouradniceY = souradniceY;
            Avatar = avatar;
            AktualniSmerNatoceni = smerNatoceni;
        }

        /// <summary>
        /// Metoda slouží k otočení agenta v bludišti o 90° doleva
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Výjimka se vystaví, pokud aktuální směr natočení je neplatný</exception>
        public void OtocSeO90StupnuDoleva()
        {
            switch (AktualniSmerNatoceni)
            {
                case SmerNatoceni.Sever:
                    AktualniSmerNatoceni = SmerNatoceni.Zapad;
                    break;

                case SmerNatoceni.Jih:
                    AktualniSmerNatoceni = SmerNatoceni.Vychod;
                    break;

                case SmerNatoceni.Vychod:
                    AktualniSmerNatoceni = SmerNatoceni.Sever;
                    break;

                case SmerNatoceni.Zapad:
                    AktualniSmerNatoceni = SmerNatoceni.Jih;
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(AktualniSmerNatoceni), $"Neplatný směr natočení: {AktualniSmerNatoceni} !");
            }
        }

        /// <summary>
        /// Metoda slouží k otočení agenta v bludišti o 90° doprava
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Výjimka se vystaví, pokud aktuální směr natočení je neplatný</exception>
        public void OtocSeO90StupnuDoprava()
        {
            switch (AktualniSmerNatoceni)
            {
                case SmerNatoceni.Sever:
                    AktualniSmerNatoceni = SmerNatoceni.Vychod;
                    break;

                case SmerNatoceni.Jih:
                    AktualniSmerNatoceni = SmerNatoceni.Zapad;
                    break;

                case SmerNatoceni.Vychod:
                    AktualniSmerNatoceni = SmerNatoceni.Jih;
                    break;

                case SmerNatoceni.Zapad:
                    AktualniSmerNatoceni = SmerNatoceni.Sever;
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(AktualniSmerNatoceni), $"Neplatný směr natočení: {AktualniSmerNatoceni} !");
            }
        }

        /// <summary>
        /// Metoda slouží k otočení agenta v bludišti o 180°
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Výjimka se vystaví, pokud aktuální směr natočení je neplatný</exception>
        public void OtocSeO180Stupnu()
        {
            switch (AktualniSmerNatoceni)
            {
                case SmerNatoceni.Sever:
                    AktualniSmerNatoceni = SmerNatoceni.Jih;
                    break;

                case SmerNatoceni.Jih:
                    AktualniSmerNatoceni = SmerNatoceni.Sever;
                    break;

                case SmerNatoceni.Vychod:
                    AktualniSmerNatoceni = SmerNatoceni.Zapad;
                    break;

                case SmerNatoceni.Zapad:
                    AktualniSmerNatoceni = SmerNatoceni.Vychod;
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(AktualniSmerNatoceni), $"Neplatný směr natočení: {AktualniSmerNatoceni} !");
            }
        }

        /// <summary>
        /// Metoda slouží k posunu agenta v bludišti o jedno pole dopředu
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Výjimka se vystaví, pokud aktuální směr natočení je neplatný</exception>
        public void PosunSeOPoleDopredu()
        {
            switch (AktualniSmerNatoceni)
            {
                case SmerNatoceni.Sever:
                    SouradniceY -= PocetKroku;
                    break;

                case SmerNatoceni.Jih:
                    SouradniceY += PocetKroku;
                    break;

                case SmerNatoceni.Vychod:
                    SouradniceX += PocetKroku;
                    break;

                case SmerNatoceni.Zapad:
                    SouradniceX -= PocetKroku;
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(AktualniSmerNatoceni), $"Neplatný směr natočení: {AktualniSmerNatoceni} !");
            }
        }

        /// <summary>
        /// Přepsaná metoda ToString() pro textový výpis
        /// </summary>
        /// <returns>Vrací textový výpis vybraných atributů agenta</returns>
        public override string ToString()
        {
            return $"X: {SouradniceX}, Y: {SouradniceY}, Směr natočení: {AktualniSmerNatoceni}";
        }
    }
}
