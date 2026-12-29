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
        App.ApplyUiFontScale(_config.UiFontScale);
        UpdateResponsiveColumnWidths();

        Title = string.IsNullOrWhiteSpace(_config.WatermarkText)
            ? "Generador de Reportes de Uso de Bases de Datos"
            : $"Generador de Reportes de Uso de Bases de Datos — {_config.WatermarkText}";
        TxtBrandInst.Text = _config.InstitutionName.ToUpperInvariant();
        TxtOutputFolder.Text = _config.DefaultOutputFolder;
        ManualPanel.OutputFolder = _config.DefaultOutputFolder;

        bool hasChrome = ChromePdfService.FindGoogleChromePath() is not null;
        TxtChromeStatus.Text = hasChrome ? "Chrome detectado" : "Chrome no instalado";
        TxtCredStatus.Text = _config.HasValidCredentials() ? "Configuración lista" : "Falta configurar Elogim";

        RefreshNextReportSummary();
    }

    private void UpdateResponsiveColumnWidths()
    {
        double scale = Math.Clamp(_config.UiFontScale, 1.0, 1.45);
        ColSidebar.Width = new GridLength(_sidebarCollapsed ? 52 : Math.Round(228 * scale));
        ColParams.Width = new GridLength(Math.Round(455 * Math.Min(scale, 1.25)));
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
        UpdateResponsiveColumnWidths();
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

    private void NavGuide_Click(object sender, RoutedEventArgs e)
    {
        var guide = new GuideWindow(_config) { Owner = this };
        guide.ShowDialog();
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

    private void BtnBrowseExistingPdf_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Abrir reporte PDF en el visor",
            Filter = "Archivos PDF (*.pdf)|*.pdf",
            InitialDirectory = Directory.Exists(TxtOutputFolder.Text) ? TxtOutputFolder.Text : ConfigService.GetDefaultDownloadsFolder()
        };

        if (dialog.ShowDialog(this) == true)
        {
            _lastGeneratedPdfPath = dialog.FileName;
            _lastOutputFolder = Path.GetDirectoryName(dialog.FileName);
            PostActionsPanel.Visibility = Visibility.Visible;
            ShowRealPdfInViewer(dialog.FileName);
        }
    }

    private void PreviewInputs_Changed(object sender, EventArgs e)
    {
        if (IsLoaded) RefreshNextReportSummary();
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

    private void RefreshNextReportSummary()
    {
        if (_config is null || TxtNextReportTitle is null) return;
        var opts = BuildCurrentOptions();
        if (opts.StartMonth > opts.EndMonth) opts.EndMonth = opts.StartMonth;

        TxtNextReportTitle.Text = opts.BuildTitle();
        TxtNextReportFooter.Text = opts.BuildFooterAuthorLine(_config);
    }

    private void BtnZoomOut_Click(object sender, RoutedEventArgs e) => ApplyZoom(_previewZoom - 0.15);
    private void BtnZoomIn_Click(object sender, RoutedEventArgs e) => ApplyZoom(_previewZoom + 0.15);
    private void BtnZoomReset_Click(object sender, RoutedEventArgs e) => ApplyZoom(1.0);

    private void ApplyZoom(double zoom)
    {
        _previewZoom = Math.Clamp(Math.Round(zoom, 2), 0.5, 2.0);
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
