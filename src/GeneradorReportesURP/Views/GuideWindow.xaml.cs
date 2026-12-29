using System.Windows;
using GeneradorReportesURP.Models;

namespace GeneradorReportesURP.Views;

public partial class GuideWindow : Window
{
    public GuideWindow(AppConfig config)
    {
        InitializeComponent();
        TxtGuideSubtitle.Text = $"{config.InstitutionName} · Modo automático con Google Chrome y respaldo sin conexión.";
        TxtConfigHelp.Text =
            $"Desde Configuración puede actualizar la URL de Elogim, usuario, contraseña (cifrada con Windows DPAPI), logotipo, datos de contacto y el tamaño de letra de la interfaz sin afectar el formato del PDF.\n" +
            $"Autor predeterminado actual: {config.DefaultHeadName} ({config.DefaultHeadRole}).";
    }

    private void BtnClose_Click(object sender, RoutedEventArgs e) => Close();
}
