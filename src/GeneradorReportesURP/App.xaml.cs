using System.Windows;

namespace GeneradorReportesURP;

public partial class App : Application
{
    public static void ApplyUiFontScale(double scale)
    {
        if (Current is null) return;
        double clamped = Math.Clamp(scale, 0.9, 1.5);
        Current.Resources["UiFontXs"] = Math.Round(11.5 * clamped, 1);
        Current.Resources["UiFontSm"] = Math.Round(12.0 * clamped, 1);
        Current.Resources["UiFontMd"] = Math.Round(13.0 * clamped, 1);
        Current.Resources["UiFontLg"] = Math.Round(14.5 * clamped, 1);
        Current.Resources["UiFontIcon"] = Math.Round(15.0 * clamped, 1);
    }

    private void Application_Startup(object sender, StartupEventArgs e)
    {
        var mainWindow = new MainWindow();
        mainWindow.Show();
    }
}
