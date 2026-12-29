using System.Diagnostics;
using System.Windows;
using GeneradorReportesURP.Models;
using GeneradorReportesURP.Services;
using Microsoft.Web.WebView2.Core;

namespace GeneradorReportesURP;

public partial class MainWindow
{
    private async void BtnGenerate_Click(object sender, RoutedEventArgs e)
    {
        var opts = BuildCurrentOptions();
        if (!_isManualMode && opts.StartMonth > opts.EndMonth)
        {
            MessageBox.Show(this, "El mes de inicio no puede ser posterior al mes de fin.", "Periodo inválido", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (_isManualMode && ManualPanel.Entries.Count == 0)
        {
            MessageBox.Show(this, "Agregue al menos un archivo CSV mensual antes de generar el reporte.", "Faltan archivos", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (opts.UseCustomAuthor)
        {
            if (string.IsNullOrWhiteSpace(opts.AuthorName) ||
                string.IsNullOrWhiteSpace(opts.AuthorRole) ||
                string.IsNullOrWhiteSpace(opts.AuthorEmail) ||
                !opts.AuthorEmail.Contains('@'))
            {
                MessageBox.Show(this,
                    "Al activar 'Especificar otro autor del reporte', debe completar Autor, Cargo y un Correo electrónico válido.\n(El código de alumno es opcional).",
                    "Faltan datos de autoría", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
        }

        SetRunningState(true);
        _cts = new CancellationTokenSource();
        var progress = new Progress<ProgressUpdate>(u =>
        {
            ProgBar.Value = u.Percentage;
            TxtProgressPct.Text = $"{u.Percentage}%";
            TxtProgressStage.Text = u.Stage;
            if (!string.IsNullOrWhiteSpace(u.LogLine)) AppendLog(u.LogLine);
        });

        try
        {
            WorkflowOutput result;
            if (_isManualMode)
            {
                opts.Year = ManualPanel.SelectedYear;
                result = await _workflow.RunManualAsync(
                    _config, opts, ManualPanel.BuildMonthlyDictionary(),
                    ManualPanel.SuscripcionPath, ManualPanel.AccesoAbiertoPath, ManualPanel.LibrePath,
                    progress, _cts.Token);
            }
            else
            {
                result = await _workflow.RunAutomaticAsync(_config, opts, progress, _cts.Token);
            }

            foreach (var warn in result.Warnings) AppendLog($"[AVISO] {warn}");
            _lastGeneratedPdfPath = result.PdfPath;
            _lastOutputFolder = result.OutputFolder;
            PostActionsPanel.Visibility = Visibility.Visible;
            ShowRealPdfInViewer(result.PdfPath);
        }
        catch (OperationCanceledException)
        {
            TxtProgressStage.Text = "Operación cancelada";
            AppendLog("[INFO] Operación cancelada por el usuario.");
        }
        catch (Exception ex)
        {
            TxtProgressStage.Text = "Error en la generación";
            var firstLine = (ex.Message ?? string.Empty).Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? ex.GetType().Name;
            AppendLog($"[ERROR] {firstLine}");
            var friendly = ErrorMessageFormatter.ToFriendlyMessage(ex, _isManualMode);
            MessageBox.Show(this, friendly, "No se pudo generar el reporte", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally
        {
            SetRunningState(false);
            _cts?.Dispose();
            _cts = null;
        }
    }

    private async void ShowRealPdfInViewer(string pdfPath)
    {
        try
        {
            if (PdfWebView.CoreWebView2 is null)
            {
                var wvData = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "GeneradorReportesURP", "WebView2");
                Directory.CreateDirectory(wvData);
                var env = await CoreWebView2Environment.CreateAsync(userDataFolder: wvData);
                await PdfWebView.EnsureCoreWebView2Async(env);
            }
            PdfWebView.ZoomFactor = _previewZoom;
            PdfWebView.Source = new Uri(pdfPath);
            PdfEmptyState.Visibility = Visibility.Collapsed;
            PdfWebView.Visibility = Visibility.Visible;
            TxtViewerMode.Text = Path.GetFileName(pdfPath);
        }
        catch (Exception ex)
        {
            AppendLog($"[AVISO] No se pudo cargar WebView2 ({ex.Message}). Use 'Abrir PDF' para ver el archivo.");
        }
    }

    private void SetRunningState(bool running)
    {
        BtnGenerate.IsEnabled = !running;
        BtnCancelRun.Visibility = running ? Visibility.Visible : Visibility.Collapsed;
        NavAuto.IsEnabled = !running;
        NavManual.IsEnabled = !running;
        NavConfig.IsEnabled = !running;
        if (running)
        {
            ProgBar.Value = 0;
            TxtProgressPct.Text = "0%";
            PostActionsPanel.Visibility = Visibility.Collapsed;
            if (PdfWebView.CoreWebView2 is not null)
            {
                PdfWebView.Source = new Uri("about:blank");
            }
        }
    }

    private void BtnCancelRun_Click(object sender, RoutedEventArgs e) => _cts?.Cancel();

    private void BtnOpenPdf_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(_lastGeneratedPdfPath) && File.Exists(_lastGeneratedPdfPath))
            Process.Start(new ProcessStartInfo(_lastGeneratedPdfPath) { UseShellExecute = true });
    }

    private void BtnOpenFolder_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(_lastOutputFolder) && Directory.Exists(_lastOutputFolder))
        {
            var psi = new ProcessStartInfo("explorer.exe") { UseShellExecute = false };
            psi.ArgumentList.Add(_lastOutputFolder);
            Process.Start(psi);
        }
    }
}
