using NNUI1_Semestralni_prace_1.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NNUI1_Semestralni_prace_1.ViewModels
{
    /// <summary>
    /// ViewModel pro navigaci mezi obrazovkami
    /// </summary>
    public class HlavniOknoViewModel : BaseViewModel
    {
        /// <summary>
        /// Servis pro správu dialogů
        /// </summary>
        private readonly IDialogService _dialogService;

        /// <summary>
        /// ViewModel bodu A
        /// </summary>
        public BodAViewModel BodAVM { get; }

        /// <summary>
        /// ViewModel bodu C
        /// </summary>
        public BodCViewModel BodCVM { get; }

        /// <summary>
        /// Bezparametrický konstruktor pro inicializaci ViewModelu
        /// </summary>
        public HlavniOknoViewModel()
        {
            _dialogService = new DialogService();

            BodAVM = new BodAViewModel(_dialogService);
            BodCVM = new BodCViewModel(_dialogService);
        }
    }
}
