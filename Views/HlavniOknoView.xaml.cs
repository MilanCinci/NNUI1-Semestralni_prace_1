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
using System.Windows.Shapes;

namespace NNUI1_Semestralni_prace_1.Views
{
    /// <summary>
    /// View, které je vázané na HlavniOknoViewModel
    /// </summary>
    public partial class HlavniOknoView : Window
    {
        /// <summary>
        /// Bezparametrický konstruktor pro inicializi okna
        /// </summary>
        public HlavniOknoView()
        {
            InitializeComponent();

            DataContext = new HlavniOknoViewModel();
        }
    }
}
