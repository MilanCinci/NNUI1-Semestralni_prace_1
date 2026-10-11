using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

namespace NNUI1_Semestralni_prace_1.Perzistence
{
    public static class SpravaSouboru
    {
        private const string CestaKObrazkum = "Images";

        public static BitmapImage? NactiObrazek(string nazevSouboru)
        {
            if(nazevSouboru == String.Empty || String.IsNullOrWhiteSpace(nazevSouboru))
            {
                throw new ArgumentException("Cesta k souboru nemůže být prázdná ani NULL!", nameof(nazevSouboru));
            }

            string baseAdresar = AppDomain.CurrentDomain.BaseDirectory;
            string adresarImages = Path.Combine(baseAdresar, CestaKObrazkum);

            string? cilovaCesta = null;

            if(File.Exists(Path.Combine(adresarImages, nazevSouboru)))
            {
                cilovaCesta = Path.Combine(adresarImages, nazevSouboru);
            }

            else if(File.Exists(Path.Combine(baseAdresar, nazevSouboru)))
            {
                cilovaCesta = Path.Combine(baseAdresar, nazevSouboru);
            }

            if(cilovaCesta == null)
            {
                throw new FileNotFoundException($"Obrázek {nazevSouboru} nebyl nalezen ani v {CestaKObrazkum}, ani v kořenové složce!", 
                    nameof(cilovaCesta));
            }

            return new BitmapImage(new Uri(cilovaCesta));
        }
    }
}
