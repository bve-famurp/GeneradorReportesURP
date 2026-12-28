using System.Windows;
using GeneradorReportesURP.Models;
using GeneradorReportesURP.Services;
using Microsoft.Win32;

namespace GeneradorReportesURP.Views;

public partial class ConfigWindow : Window
{
    private readonly ConfigService _configService;
    private readonly AppConfig _working;
    private bool _passwordVisible;

    public AppConfig UpdatedConfig => _working;

    public ConfigWindow(AppConfig current, ConfigService configService)
    {
        InitializeComponent();
        _configService = configService;
        _working = current.Clone();
        LoadFields();
    }

    private void LoadFields()
    {
        TxtUrl.Text = _working.ElogimUrl;
        TxtUser.Text = _working.ElogimUser;
        PwdPass.Password = _working.ElogimPasswordPlain;
        TxtPassVisible.Text = _working.ElogimPasswordPlain;

        TxtInst.Text = _working.InstitutionName;
        TxtWatermark.Text = _working.WatermarkText;
        TxtHeader.Text = _working.HeaderLibraryTitle;
        TxtLogo.Text = _working.LogoRelativePath;
        TxtHeadName.Text = _working.DefaultHeadName;
        TxtHeadRole.Text = _working.DefaultHeadRole;
        TxtHeadEmail.Text = _working.DefaultHeadEmail;
        TxtContactLib.Text = _working.ContactLibraryName;
        TxtContactPhone.Text = _working.ContactPhone;
    }

    private void BtnTogglePass_Click(object sender, RoutedEventArgs e)
    {
        _passwordVisible = !_passwordVisible;
        if (_passwordVisible)
        {
            TxtPassVisible.Text = PwdPass.Password;
            PwdPass.Visibility = Visibility.Collapsed;
            TxtPassVisible.Visibility = Visibility.Visible;
            BtnTogglePass.Content = "Ocultar";
        }
        else
        {
            PwdPass.Password = TxtPassVisible.Text;
            TxtPassVisible.Visibility = Visibility.Collapsed;
            PwdPass.Visibility = Visibility.Visible;
            BtnTogglePass.Content = "Ver";
        }
    }

    private void BtnBrowseLogo_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Seleccionar logotipo institucional",
            Filter = "Imágenes (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg"
        };

        if (dialog.ShowDialog(this) == true)
        {
            try
            {
                var relPath = _configService.CopyLogoToLocalBranding(dialog.FileName);
                _working.LogoRelativePath = relPath;
                TxtLogo.Text = relPath;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Logotipo", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        var url = TxtUrl.Text.Trim();
        if (!string.IsNullOrWhiteSpace(url) &&
            (!Uri.TryCreate(url, UriKind.Absolute, out var parsed) || (parsed.Scheme != Uri.UriSchemeHttps && parsed.Scheme != Uri.UriSchemeHttp)))
        {
            MessageBox.Show(this, "Ingrese una URL válida que inicie con https:// o http://", "URL inválida", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        _working.ElogimUrl = url;
        _working.ElogimUser = TxtUser.Text.Trim();
        _working.ElogimPasswordPlain = _passwordVisible ? TxtPassVisible.Text : PwdPass.Password;
        _working.InstitutionName = TxtInst.Text.Trim();
        _working.WatermarkText = TxtWatermark.Text.Trim();
        _working.HeaderLibraryTitle = TxtHeader.Text.Trim();
        _working.DefaultHeadName = TxtHeadName.Text.Trim();
        _working.DefaultHeadRole = TxtHeadRole.Text.Trim();
        _working.DefaultHeadEmail = TxtHeadEmail.Text.Trim();
        _working.ContactLibraryName = TxtContactLib.Text.Trim();
        _working.ContactPhone = TxtContactPhone.Text.Trim();

        _configService.Save(_working);
        DialogResult = true;
        Close();
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
