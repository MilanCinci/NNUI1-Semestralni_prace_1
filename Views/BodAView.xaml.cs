using NNUI1_Semestralni_prace_1.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace NNUI1_Semestralni_prace_1.Views
{
    /// <summary>
    /// View, které je vázané na BodAViewModel
    /// </summary>
    public partial class BodAView : UserControl
    {
        /// <summary>
        /// Bezparametrický konstruktor pro inicializi okna
        /// </summary>
        public BodAView()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Metoda slouží k nastavení startu v bludišti
        /// </summary>
        /// <param name="sender">sender</param>
        /// <param name="e">eventArgs</param>
        private void Image_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (DataContext is BodAViewModel vm && sender is Image img && img.Source is BitmapSource bmp)
            {
                Point pozice = e.GetPosition(img);

                // Přepočet ze zobrazených souřadnic na reálné pixely bitmapy
                int pixelX = (int)(pozice.X * bmp.PixelWidth / img.ActualWidth);
                int pixelY = (int)(pozice.Y * bmp.PixelHeight / img.ActualHeight);

                vm.NastavStart(pixelX, pixelY);
            }
        }

        /// <summary>
        /// Metoda slouží k nastavení cíle v bludišti
        /// </summary>
        /// <param name="sender">sender</param>
        /// <param name="e">eventArgs</param>
        private void Image_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (DataContext is BodAViewModel vm && sender is Image img && img.Source is BitmapSource bmp)
            {
                Point pozice = e.GetPosition(img);

                // Přepočet ze zobrazených souřadnic na reálné pixely bitmapy
                int pixelX = (int)(pozice.X * bmp.PixelWidth / img.ActualWidth);
                int pixelY = (int)(pozice.Y * bmp.PixelHeight / img.ActualHeight);

                vm.NastavCil(pixelX, pixelY);
            }
        }
    }
}
