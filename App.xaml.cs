using System.Configuration;
using System.Data;
using System.Windows;

namespace NNUI1_Semestralni_prace_1
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {

    protected override void OnStartup(StartupEventArgs e)
    {
            // Zachycení pádů v UI vlákně
            DispatcherUnhandledException += (s, args) =>
            {
                Exception? ex = args.Exception;
                string detail = "";
                while (ex != null)
                {
                    detail += $"{ex.GetType().Name}: {ex.Message}\n\n";
                    ex = ex.InnerException;
                }

                MessageBox.Show(detail, "Detailní chyba", MessageBoxButton.OK, MessageBoxImage.Error);
                args.Handled = true;
            };

            // Zachycení pádů na pozadí
            AppDomain.CurrentDomain.UnhandledException += (s, args) =>
            {
                if (args.ExceptionObject is Exception ex)
                {
                    MessageBox.Show($"Kritická chyba běhového prostředí:\n\n{ex.Message}\n\nStack:\n{ex.StackTrace}",
                                    "Kritická chyba", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            };

            base.OnStartup(e);
        }
    }
}
