using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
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
    /// View pro čekací dialog při hledání cesty bez animace
    /// </summary>
    public partial class CekaciDialogView : Window
    {
        /// <summary>
        /// Příznak udávající, zda je uživateli povoleno zavření dialogu
        /// </summary>
        private bool jePovolenoZavreniDialogu = false;

        /// <summary>
        /// Bezparametrický konstruktor pro inicializi okna
        /// </summary>
        public CekaciDialogView()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Přepsání OnClosing metody, aby se zrušilo zavření dialogu, dokud nebude vypočítána cesta
        /// </summary>
        /// <param name="e">CancelEventArgs</param>
        protected override void OnClosing(CancelEventArgs e)
        {
            if (!jePovolenoZavreniDialogu)
            {
                e.Cancel = true;
                return;
            }

            base.OnClosing(e);
        }

        /// <summary>
        /// Metoda slouží k nastavení povolení zavřít dialog a následně ho zavře
        /// </summary>
        public void ZavriDialog()
        {
            jePovolenoZavreniDialogu |= true;
            Close();
        }
    }
}
