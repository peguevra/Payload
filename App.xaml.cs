
using System.Windows;

namespace Payload;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        PayloadOptions options;

        try
        {
            options = PayloadOptions.Parse(e.Args);
        }
        catch (ArgumentException ex)
        {
            MessageBox.Show(
                ex.Message,
                "Payload",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            Shutdown(1);
            return;
        }

        var window = new MainWindow(options);

        MainWindow = window;
        window.Show();
    }
}
