using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;

namespace NNUI1_Semestralni_prace_1.Models
{
    public class Agent
    {
        private const int PocetKroku = 1;     

        public int SouradniceX { get; set; }
        public int SouradniceY { get; set; }
        public Image? Avatar { get; set; }
        public SmerNatoceni AktualniSmerNatoceni { get; set; }

        public Agent() { }

        public Agent(int souradniceX, int souradniceY, Image? avatar, SmerNatoceni smerNatoceni)
        {
            SouradniceX = souradniceX;
            SouradniceY = souradniceY;
            Avatar = avatar;
            AktualniSmerNatoceni = smerNatoceni;
        }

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

        public override string ToString()
        {
            return $"X: {SouradniceX}, Y: {SouradniceY}, Směr natočení: {AktualniSmerNatoceni}";
        }
    }
}
