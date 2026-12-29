using System;
using System.Windows;

namespace RobocopyGUI
{
    internal static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            try
            {
                var app = new Application();
                app.ShutdownMode = ShutdownMode.OnMainWindowClose;
                app.DispatcherUnhandledException += delegate(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
                {
                    MessageBox.Show(
                        "Ha ocurrido un error inesperado:\n\n" + e.Exception.Message,
                        "Robocopy GUI — Error",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                    e.Handled = true;
                };

                var mainWindow = new MainWindow();
                app.Run(mainWindow);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "No se pudo iniciar Robocopy GUI:\n\n" + ex.ToString(),
                    "Error de inicio",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
    }
}
