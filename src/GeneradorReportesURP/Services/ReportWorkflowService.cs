using GeneradorReportesURP.Models;

namespace GeneradorReportesURP.Services;

public sealed record WorkflowOutput(
    string PdfPath,
    string OutputFolder,
    ConsolidatedReportData Data,
    IReadOnlyList<string> Warnings);

public sealed class ReportWorkflowService
{
    private readonly ConfigService _configService;
    private readonly ElogimScraperService _scraper = new();
    private readonly DataProcessorService _processor = new();
    private readonly ReportHtmlBuilder _htmlBuilder = new();
    private readonly ChromePdfService _pdfService = new();

    public ReportWorkflowService(ConfigService configService)
    {
        _configService = configService;
    }

    public async Task<WorkflowOutput> RunAutomaticAsync(
        AppConfig config,
        ReportOptions options,
        IProgress<ProgressUpdate>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ValidateOutputFolder(options.OutputFolder);

        var csvDir = Path.Combine(options.OutputFolder, "datos_csv");
        var scraped = await _scraper.ExtractSemesterAsync(config, options, csvDir, progress, cancellationToken);

        progress?.Report(new ProgressUpdate(91, "Consolidando datos...", "[INFO] Calculando totales y validando coherencia..."));
        var consolidated = _processor.BuildConsolidated(
            options.Year,
            scraped.MonthlyCsvPaths,
            scraped.SuscripcionCsvPath,
            scraped.AccesoAbiertoCsvPath,
            scraped.LibreCsvPath,
            options.IncludeHeatmaps ? scraped.Heatmaps : null);

        var pdfPath = await GeneratePdfFromConsolidatedAsync(consolidated, config, options, progress, cancellationToken);
        return new WorkflowOutput(pdfPath, options.OutputFolder, consolidated, scraped.Warnings);
    }

    public async Task<WorkflowOutput> RunManualAsync(
        AppConfig config,
        ReportOptions options,
        IReadOnlyDictionary<int, string> monthlyCsvPaths,
        string? suscripcionCsv = null,
        string? accesoAbiertoCsv = null,
        string? libreCsv = null,
        IProgress<ProgressUpdate>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ValidateOutputFolder(options.OutputFolder);

        progress?.Report(new ProgressUpdate(25, "Leyendo archivos CSV...", "[INFO] Procesando archivos seleccionados..."));
        var consolidated = _processor.BuildConsolidated(
            options.Year,
            monthlyCsvPaths,
            suscripcionCsv,
            accesoAbiertoCsv,
            libreCsv,
            heatmaps: null);

        var effectiveOptions = new ReportOptions
        {
            Year = options.Year,
            StartMonth = consolidated.Months[0],
            EndMonth = consolidated.Months[^1],
            UseCustomAuthor = options.UseCustomAuthor,
            AuthorName = options.AuthorName,
            AuthorRole = options.AuthorRole,
            AuthorEmail = options.AuthorEmail,
            AuthorCode = options.AuthorCode,
            OutputFolder = options.OutputFolder,
            IncludeHeatmaps = false
        };

        var pdfPath = await GeneratePdfFromConsolidatedAsync(consolidated, config, effectiveOptions, progress, cancellationToken);
        return new WorkflowOutput(pdfPath, options.OutputFolder, consolidated, []);
    }

    private async Task<string> GeneratePdfFromConsolidatedAsync(
        ConsolidatedReportData consolidated,
        AppConfig config,
        ReportOptions options,
        IProgress<ProgressUpdate>? progress,
        CancellationToken ct)
    {
        progress?.Report(new ProgressUpdate(95, "Exportando PDF institucional...", "[INFO] Generando gráficos vectoriales y PDF con Google Chrome..."));

        var html = _htmlBuilder.BuildHtml(consolidated, options, config);
        var pdfPath = Path.Combine(options.OutputFolder, options.BuildFileName());
        var logoPath = _configService.ResolveLogoFullPath(config);
        var footerLine = options.BuildFooterAuthorLine(config);

        await _pdfService.ExportInstitutionalPdfAsync(html, pdfPath, config, footerLine, logoPath, ct);

        progress?.Report(new ProgressUpdate(100, "Reporte generado correctamente", $"[OK] PDF guardado en: {pdfPath}"));
        return pdfPath;
    }

    private static void ValidateOutputFolder(string folder)
    {
        if (string.IsNullOrWhiteSpace(folder))
            throw new InvalidOperationException("Seleccione una carpeta de destino antes de generar el reporte.");

        Directory.CreateDirectory(folder);
    }
}
