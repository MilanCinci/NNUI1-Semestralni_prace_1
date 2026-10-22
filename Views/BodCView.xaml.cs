using NNUI1_Semestralni_prace_1.ViewModels;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace NNUI1_Semestralni_prace_1.Views
{
    /// <summary>
    /// View, které je vázané na BodCViewModel
    /// </summary>
    public partial class BodCView : UserControl
    {
        /// <summary>
        /// Bezparametrický konstruktor pro inicializi okna
        /// </summary>
        public BodCView()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Metoda slouží k získání souřadnice buňky v bludišti
        /// </summary>
        /// <param name="e">mouseEventArgs</param>
        /// <returns>Vrací souřadnice [X, Y] dané buňky</returns>
        private (int mapaSouradniceX, int mapaSouradniceY)? ZiskejBunkuVBludisti(MouseEventArgs e)
        {
            if (DataContext is not BodCViewModel vm || vm.Bludiste == null)
            {
                return null;
            }

            Point poziceBunky = e.GetPosition(ImgBludiste);

            if (ImgBludiste.ActualWidth <= 0 || ImgBludiste.ActualHeight <= 0)
            {
                return null;
            }

            // Přepočet z obrazovky na pixely původního obrázku
            double pixelSouradniceX = poziceBunky.X / ImgBludiste.ActualWidth * vm.Bludiste.PixelWidth;
            double pixelSouradniceY = poziceBunky.Y / ImgBludiste.ActualHeight * vm.Bludiste.PixelHeight;

            // Kontrola, zda pixel leží v ohraničeném bludišti a přepočet na buňku mapy
            if (vm.PrevedPixelNaMapu(pixelSouradniceX, pixelSouradniceY, out int mapaSouradniceX, out int mapaSouradniceY))
            {
                return (mapaSouradniceX, mapaSouradniceY);
            }

            return null;
        }

        /// <summary>
        /// Metoda slouží k nastavení startu v bludišti
        /// </summary>
        /// <param name="sender">sender</param>
        /// <param name="e">eventArgs</param>
        private void Image_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            (int x, int y)? bunka = ZiskejBunkuVBludisti(e);
            if (bunka.HasValue && DataContext is BodCViewModel vm)
            {
                vm.NastavStart(bunka.Value.x, bunka.Value.y);
            }
        }

        /// <summary>
        /// Metoda slouží k nastavení cíle v bludišti
        /// </summary>
        /// <param name="sender">sender</param>
        /// <param name="e">eventArgs</param>
        private void Image_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            (int x, int y)? bunka = ZiskejBunkuVBludisti(e);
            if (bunka.HasValue && DataContext is BodCViewModel vm)
            {
                vm.NastavCil(bunka.Value.x, bunka.Value.y);
            }
        }
    }
}