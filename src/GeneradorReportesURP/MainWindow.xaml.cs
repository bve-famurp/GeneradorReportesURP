using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GeneradorReportesURP.Models;
using GeneradorReportesURP.Services;
using GeneradorReportesURP.Views;
using Microsoft.Win32;

namespace GeneradorReportesURP;

public partial class MainWindow : Window
{
    private readonly ConfigService _configService = new();
    private readonly ReportWorkflowService _workflow;
    private AppConfig _config;

    private bool _sidebarCollapsed;
    private bool _isManualMode;
    private double _previewZoom = 1.0;
    private string _activePreviewKey = "portada";
    private string? _lastGeneratedPdfPath;
    private string? _lastOutputFolder;
    private CancellationTokenSource? _cts;

    public MainWindow()
    {
        InitializeComponent();
        _workflow = new ReportWorkflowService(_configService);
        _config = _configService.Load();

        InitDropdowns();
        ManualPanel.ChooseFolderRequested += (_, _) => ChooseOutputFolder();
        ApplyConfigToUi();
        SetActiveMode(manual: false);
        AppendLog("[INFO] Sistema iniciado. Seleccione el periodo y presione 'Generar reporte PDF'.");
    }

    private void InitDropdowns()
    {
        int year = DateTime.Now.Year;
        for (int y = year + 1; y >= year - 4; y--) CmbYear.Items.Add(y);
        CmbYear.SelectedItem = year;

        for (int m = 1; m <= 12; m++)
        {
            var name = SpanishMonths.GetName(m);
            CmbStartMonth.Items.Add(name);
            CmbEndMonth.Items.Add(name);
        }
        CmbStartMonth.SelectedIndex = 7; // Agosto
        CmbEndMonth.SelectedIndex = 11;  // Diciembre
    }

    private void ApplyConfigToUi()
    {
        Title = string.IsNullOrWhiteSpace(_config.WatermarkText)
            ? "Generador de Reportes de Uso de Bases de Datos"
            : $"Generador de Reportes de Uso de Bases de Datos — {_config.WatermarkText}";
        TxtBrandInst.Text = _config.InstitutionName.ToUpperInvariant();
        TxtOutputFolder.Text = _config.DefaultOutputFolder;
        ManualPanel.OutputFolder = _config.DefaultOutputFolder;

        bool hasChrome = ChromePdfService.FindGoogleChromePath() is not null;
        TxtChromeStatus.Text = hasChrome ? "Chrome detectado" : "Chrome no instalado";
        TxtCredStatus.Text = _config.HasValidCredentials() ? "Configuración lista" : "Falta configurar Elogim";

        RefreshMockPreview();
    }

    private void SetActiveMode(bool manual)
    {
        _isManualMode = manual;
        PanelAuto.Visibility = manual ? Visibility.Collapsed : Visibility.Visible;
        ManualPanel.Visibility = manual ? Visibility.Visible : Visibility.Collapsed;
        TxtPanelHeader.Text = manual ? "Respaldo manual (desde CSV)" : "Parámetros del reporte";
        BtnGenerate.Content = manual ? "Generar reporte PDF (sin conexión)" : "Generar reporte PDF";

        StyleNavButton(NavAuto, active: !manual);
        StyleNavButton(NavManual, active: manual);
    }

    private void StyleNavButton(Button btn, bool active)
    {
        btn.Background = active ? (Brush)FindResource("SidebarActive") : Brushes.Transparent;
        btn.BorderBrush = active ? (Brush)FindResource("SidebarAccent") : Brushes.Transparent;
        btn.Foreground = active ? Brushes.White : (Brush)FindResource("SidebarText");
    }

    private void BtnToggleSidebar_Click(object sender, RoutedEventArgs e)
    {
        _sidebarCollapsed = !_sidebarCollapsed;
        ColSidebar.Width = new GridLength(_sidebarCollapsed ? 52 : 224);
        var vis = _sidebarCollapsed ? Visibility.Collapsed : Visibility.Visible;
        SidebarBrand.Visibility = vis;
        SidebarFooter.Visibility = vis;
        LblNavAuto.Visibility = vis;
        LblNavManual.Visibility = vis;
        LblNavConfig.Visibility = vis;
        LblNavGuide.Visibility = vis;
    }

    private void NavAuto_Click(object sender, RoutedEventArgs e) => SetActiveMode(manual: false);
    private void NavManual_Click(object sender, RoutedEventArgs e) => SetActiveMode(manual: true);

    private void NavConfig_Click(object sender, RoutedEventArgs e)
    {
        var win = new ConfigWindow(_config, _configService) { Owner = this };
        if (win.ShowDialog() == true)
        {
            _config = win.UpdatedConfig;
            ApplyConfigToUi();
            AppendLog("[OK] Configuración guardada en config.json.");
        }
    }

    private async void NavGuide_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var guidePath = Path.Combine(_configService.BaseDirectory, "docs", "GUIA_DE_USO.pdf");
            if (!File.Exists(guidePath))
            {
                AppendLog("[INFO] Generando guía de uso en PDF...");
                try
                {
                    await UserGuideGenerator.GenerateAsync(_config, _configService, guidePath);
                }
                catch (UnauthorizedAccessException)
                {
                    guidePath = Path.Combine(Path.GetTempPath(), "GeneradorReportesURP", "GUIA_DE_USO.pdf");
                    await UserGuideGenerator.GenerateAsync(_config, _configService, guidePath);
                }
            }
            Process.Start(new ProcessStartInfo(guidePath) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"No se pudo abrir la guía de uso: {ex.Message}", "Guía de uso", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void BtnSem1_Click(object sender, RoutedEventArgs e)
    {
        CmbStartMonth.SelectedIndex = 1;
        CmbEndMonth.SelectedIndex = 6;
    }

    private void BtnSem2_Click(object sender, RoutedEventArgs e)
    {
        CmbStartMonth.SelectedIndex = 7;
        CmbEndMonth.SelectedIndex = 11;
    }

    private void BtnChooseFolder_Click(object sender, RoutedEventArgs e) => ChooseOutputFolder();

    private void ChooseOutputFolder()
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Seleccione la carpeta donde se guardará el reporte PDF",
            InitialDirectory = Directory.Exists(TxtOutputFolder.Text) ? TxtOutputFolder.Text : ConfigService.GetDefaultDownloadsFolder()
        };

        if (dialog.ShowDialog(this) == true)
        {
            TxtOutputFolder.Text = dialog.FolderName;
            ManualPanel.OutputFolder = dialog.FolderName;
            _config.DefaultOutputFolder = dialog.FolderName;
            _configService.Save(_config);
            AppendLog($"[INFO] Carpeta destino actualizada: {dialog.FolderName}");
        }
    }

    private void PreviewInputs_Changed(object sender, EventArgs e)
    {
        if (IsLoaded) RefreshMockPreview();
    }

    private void PreviewTab_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not string key) return;
        _activePreviewKey = key;

        if (key == "pdf" && !string.IsNullOrEmpty(_lastGeneratedPdfPath) && File.Exists(_lastGeneratedPdfPath))
        {
            ShowRealPdfInViewer(_lastGeneratedPdfPath);
        }
        else
        {
            PdfWebView.Visibility = Visibility.Collapsed;
            MockPreviewHost.Visibility = Visibility.Visible;
            TxtViewerMode.Text = "Vista previa A4";
            RefreshMockPreview();
        }
    }

    private ReportOptions BuildCurrentOptions() => new()
    {
        Year = CmbYear.SelectedItem is int y ? y : DateTime.Now.Year,
        StartMonth = Math.Max(1, CmbStartMonth.SelectedIndex + 1),
        EndMonth = Math.Max(1, CmbEndMonth.SelectedIndex + 1),
        AuthorName = TxtAuthor.Text.Trim(),
        AuthorRole = TxtAuthorRole.Text.Trim(),
        AuthorEmail = TxtAuthorEmail.Text.Trim(),
        OutputFolder = _isManualMode ? ManualPanel.OutputFolder : TxtOutputFolder.Text,
        IncludeHeatmaps = ChkIncludeHeatmaps.IsChecked == true,
        ShowBrowser = ChkShowChrome.IsChecked == true
    };

    private void RefreshMockPreview()
    {
        if (_config is null || PvContentPanel is null) return;
        var opts = BuildCurrentOptions();
        if (opts.StartMonth > opts.EndMonth) opts.EndMonth = opts.StartMonth;

        PvWatermark.Text = _config.WatermarkText;
        PvHeaderLeft.Text = _config.HeaderLibraryTitle;
        PvHeaderRight.Text = _config.InstitutionName;
        PvFooterAuthor.Text = opts.BuildFooterAuthorLine(_config);

        MockPreviewBuilder.PopulatePage(PvContentPanel, _activePreviewKey == "pdf" ? "portada" : _activePreviewKey, opts, _config, out var pageNum);
        PvPageNum.Text = pageNum;
    }

    private void BtnZoomOut_Click(object sender, RoutedEventArgs e) => ApplyZoom(_previewZoom - 0.15);
    private void BtnZoomIn_Click(object sender, RoutedEventArgs e) => ApplyZoom(_previewZoom + 0.15);
    private void BtnZoomReset_Click(object sender, RoutedEventArgs e) => ApplyZoom(1.0);

    private void ApplyZoom(double zoom)
    {
        _previewZoom = Math.Clamp(Math.Round(zoom, 2), 0.5, 2.0);
        PreviewScale.ScaleX = _previewZoom;
        PreviewScale.ScaleY = _previewZoom;
        if (PdfWebView.CoreWebView2 is not null)
        {
            PdfWebView.ZoomFactor = _previewZoom;
        }
        BtnZoomReset.Content = $"{Math.Round(_previewZoom * 100)}%";
    }

    private void AppendLog(string line)
    {
        TxtLog.AppendText($"{DateTime.Now:HH:mm:ss} {line}{Environment.NewLine}");
        TxtLog.ScrollToEnd();
    }
}
