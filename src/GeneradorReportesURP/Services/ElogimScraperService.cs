using System.Text.RegularExpressions;
using GeneradorReportesURP.Models;
using Microsoft.Playwright;

namespace GeneradorReportesURP.Services;

public sealed record ScraperResult(
    Dictionary<int, string> MonthlyCsvPaths,
    string? SuscripcionCsvPath,
    string? AccesoAbiertoCsvPath,
    string? LibreCsvPath,
    HeatmapData? Heatmaps,
    List<string> Warnings);

public sealed class ElogimScraperService
{
    private readonly ElogimHeatmapExtractor _heatmapExtractor = new();

    public async Task<ScraperResult> ExtractSemesterAsync(
        AppConfig config,
        ReportOptions options,
        string csvOutputDir,
        IProgress<ProgressUpdate>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ChromePdfService.EnsureChromeInstalled();

        if (!config.HasValidCredentials())
            throw new InvalidOperationException("Faltan credenciales o URL válida de Elogim. Ábralas en Configuración.");

        Directory.CreateDirectory(csvOutputDir);
        var months = SpanishMonths.GetRange(options.StartMonth, options.EndMonth);
        var monthlyPaths = new Dictionary<int, string>();
        var warnings = new List<string>();

        Report(progress, 5, "Iniciando Google Chrome...", "[INFO] Abriendo Google Chrome...");

        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Channel = "chrome",
            Headless = !options.ShowBrowser
        });

        await using var context = await browser.NewContextAsync(new BrowserNewContextOptions
        {
            AcceptDownloads = true,
            ViewportSize = new ViewportSize { Width = 1280, Height = 800 }
        });

        var page = await context.NewPageAsync();
        page.SetDefaultTimeout(30000);

        Report(progress, 12, "Iniciando sesión en Elogim...", $"[INFO] Navegando a {config.ElogimUrl}");
        var dashPage = await LoginAndOpenDashboardAsync(context, page, config, cancellationToken);
        Report(progress, 24, "Tablero inteligente abierto", "[OK] Sesión iniciada y Tablero Inteligente cargado.");

        await SwitchToTabAsync(dashPage, "Recursos", cancellationToken);

        for (int i = 0; i < months.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            int m = months[i];
            string mName = SpanishMonths.GetName(m);
            string d1 = $"{options.Year:D4}-{m:D2}-01";
            string d2 = $"{options.Year:D4}-{m:D2}-{DateTime.DaysInMonth(options.Year, m):D2}";
            int pct = 26 + (int)((i / (double)months.Count) * 38);

            Report(progress, pct, $"Descargando {mName} {options.Year}...", $"[INFO] Filtrando {mName}: {d1} a {d2}");
            await ApplyDateRangeAsync(dashPage, d1, d2, cancellationToken);
            await SwitchToTabAsync(dashPage, "Recursos", cancellationToken);

            var destPath = Path.Combine(csvOutputDir, $"{mName.ToLowerInvariant()}_{options.Year}.csv");
            await DownloadRankingCsvAsync(dashPage, destPath, cancellationToken);
            monthlyPaths[m] = destPath;
            Report(progress, pct + 5, $"{mName} descargado", $"[OK] Guardado {Path.GetFileName(destPath)}");
        }

        string fullStart = $"{options.Year:D4}-{options.StartMonth:D2}-01";
        string fullEnd = $"{options.Year:D4}-{options.EndMonth:D2}-{DateTime.DaysInMonth(options.Year, options.EndMonth):D2}";
        Report(progress, 68, "Consultando tipos de acceso...", $"[INFO] Rango completo: {fullStart} a {fullEnd}");
        await ApplyDateRangeAsync(dashPage, fullStart, fullEnd, cancellationToken);

        string? susPath = await TryDownloadAccessCategoryAsync(dashPage, "Suscripción", Path.Combine(csvOutputDir, "acceso_suscripcion.csv"), warnings, cancellationToken);
        string? openPath = await TryDownloadAccessCategoryAsync(dashPage, "Acceso abierto", Path.Combine(csvOutputDir, "acceso_abierto.csv"), warnings, cancellationToken);
        string? freePath = await TryDownloadAccessCategoryAsync(dashPage, "Libre", Path.Combine(csvOutputDir, "acceso_libre.csv"), warnings, cancellationToken);
        await ClearAllFiltersIfVisibleAsync(dashPage, cancellationToken);
        Report(progress, 80, "Tipos de acceso verificados", "[OK] Clasificación de acceso descargada.");

        HeatmapData? heatmaps = null;
        if (options.IncludeHeatmaps)
        {
            Report(progress, 84, "Extrayendo mapas de calor...", "[INFO] Abriendo Formatos y frecuencias...");
            try
            {
                await SwitchToTabAsync(dashPage, "Formatos y frecuencias", cancellationToken);
                heatmaps = await _heatmapExtractor.ExtractAsync(dashPage, cancellationToken);
                if (heatmaps is not null && (heatmaps.HasHourData || heatmaps.HasMonthData))
                    Report(progress, 89, "Mapas de calor extraídos", "[OK] Datos de frecuencia obtenidos.");
                else
                    warnings.Add("No se encontraron datos numéricos en los mapas de calor; se omitirá esa página.");
            }
            catch (Exception ex)
            {
                warnings.Add($"No se pudieron extraer los mapas de calor ({ex.Message}); el reporte continuará sin esa página.");
            }
        }

        return new ScraperResult(monthlyPaths, susPath, openPath, freePath, heatmaps, warnings);
    }

    private static async Task<IPage> LoginAndOpenDashboardAsync(IBrowserContext context, IPage page, AppConfig config, CancellationToken ct)
    {
        await page.GotoAsync(config.ElogimUrl, new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded });
        ct.ThrowIfCancellationRequested();

        var userInput = page.Locator("input[type='text'], input[name*='user' i], input[type='email']").First;
        var passInput = page.Locator("input[type='password']").First;
        await userInput.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible });
        await userInput.FillAsync(config.ElogimUser);
        await passInput.FillAsync(config.ElogimPasswordPlain);

        await page.Locator("button[type='submit'], input[type='submit'], button:has-text('Iniciar sesión')").First.ClickAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        if (await passInput.IsVisibleAsync())
        {
            throw new InvalidOperationException(
                "No se pudo iniciar sesión en Elogim. Verifique el usuario y la contraseña en Configuración.");
        }

        IPage statsPage = page;
        var statsLink = page.Locator("a:has-text('ESTADÍSTICAS'), a:has-text('Estadísticas')").First;
        if (await statsLink.IsVisibleAsync())
        {
            statsPage = await ClickAndFollowPageAsync(context, page, statsLink);
            await statsPage.SetViewportSizeAsync(1280, 800);
            await statsPage.WaitForLoadStateAsync(LoadState.NetworkIdle);
        }

        if (!statsPage.Url.Contains("/tablero/ti/dash", StringComparison.OrdinalIgnoreCase))
        {
            var consultas = statsPage.GetByRole(AriaRole.Link, new PageGetByRoleOptions { NameRegex = new Regex("CONSULTAS", RegexOptions.IgnoreCase) }).First;
            await consultas.ClickAsync();
            var tablero = statsPage.GetByRole(AriaRole.Link, new PageGetByRoleOptions { NameRegex = new Regex("Tablero inteligente", RegexOptions.IgnoreCase) }).First;
            statsPage = await ClickAndFollowPageAsync(context, statsPage, tablero);
            await statsPage.SetViewportSizeAsync(1280, 800);
            await statsPage.WaitForLoadStateAsync(LoadState.NetworkIdle);
        }

        var cancelBtn = statsPage.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Cancelar", Exact = true }).First;
        if (await cancelBtn.IsVisibleAsync()) await cancelBtn.ClickAsync();

        await WaitForDashboardReadyAsync(statsPage, ct);
        return statsPage;
    }

    private static async Task<IPage> ClickAndFollowPageAsync(IBrowserContext context, IPage current, ILocator link)
    {
        int before = context.Pages.Count;
        await link.ClickAsync();
        await current.WaitForTimeoutAsync(1200);
        if (context.Pages.Count > before)
        {
            var newest = context.Pages[^1];
            await newest.BringToFrontAsync();
            return newest;
        }
        return current;
    }

    private static async Task ApplyDateRangeAsync(IPage page, string startIso, string endIso, CancellationToken ct)
    {
        await page.EvaluateAsync(@"([d1, d2]) => {
            const setInput = (name, val) => {
                const el = document.querySelector(`input[name='${name}']`);
                if (!el) throw new Error(`Campo de fecha '${name}' no encontrado`);
                if (el._flatpickr) { el._flatpickr.setDate(val, true); }
                else { el.value = val; el.dispatchEvent(new Event('change', { bubbles: true })); }
            };
            setInput('fecha_1', d1);
            setInput('fecha_2', d2);
        }", new[] { startIso, endIso });

        await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Aplicar filtro" }).First.ClickAsync();
        await WaitForDashboardReadyAsync(page, ct);
    }

    private static async Task SwitchToTabAsync(IPage page, string tabName, CancellationToken ct)
    {
        var tab = page.GetByRole(AriaRole.Tab, new PageGetByRoleOptions { Name = tabName }).First;
        if (!await tab.IsVisibleAsync())
            tab = page.GetByRole(AriaRole.Link, new PageGetByRoleOptions { Name = tabName, Exact = true }).First;

        if (await tab.IsVisibleAsync())
        {
            await tab.ClickAsync();
            await WaitForDashboardReadyAsync(page, ct);
        }
    }

    private static async Task DownloadRankingCsvAsync(IPage page, string destinationPath, CancellationToken ct)
    {
        var csvButtons = page.Locator("button:visible").Filter(new LocatorFilterOptions { HasTextRegex = new Regex("^CSV$") });
        for (int attempt = 0; attempt < 25; attempt++)
        {
            ct.ThrowIfCancellationRequested();
            if (await csvButtons.CountAsync() >= 2) break;
            await page.WaitForTimeoutAsync(400);
        }

        int count = await csvButtons.CountAsync();
        if (count == 0)
            throw new InvalidOperationException("No se encontró el botón CSV en la tabla de recursos de Elogim.");

        var targetBtn = count >= 2 ? csvButtons.Nth(1) : csvButtons.First;
        var download = await page.RunAndWaitForDownloadAsync(() => targetBtn.ClickAsync());
        await download.SaveAsAsync(destinationPath);
    }

    private static async Task<string?> TryDownloadAccessCategoryAsync(
        IPage page, string categoryLabel, string destPath, List<string> warnings, CancellationToken ct)
    {
        try
        {
            await ClearAllFiltersIfVisibleAsync(page, ct);
            await page.GetByRole(AriaRole.Link, new PageGetByRoleOptions { Name = "Filtros", Exact = true }).First.ClickAsync();
            await page.GetByRole(AriaRole.Link, new PageGetByRoleOptions { Name = "Tipo de acceso", Exact = true }).First.ClickAsync();

            var popup = page.Locator(".popup_dialogo_style:visible").First;
            await popup.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible });

            int matched = 0;
            for (int pass = 0; pass < 4; pass++)
            {
                await popup.Locator(".select2-selection").First.ClickAsync();
                var opts = page.Locator("[role='listbox']:visible [role='option']");
                int total = await opts.CountAsync();
                bool clickedAny = false;

                for (int idx = 0; idx < total; idx++)
                {
                    var opt = opts.Nth(idx);
                    if (string.Equals(await opt.GetAttributeAsync("aria-selected"), "true", StringComparison.OrdinalIgnoreCase)) continue;
                    if ((await opt.InnerTextAsync()).Trim().Equals(categoryLabel, StringComparison.OrdinalIgnoreCase))
                    {
                        await opt.ClickAsync();
                        matched++;
                        clickedAny = true;
                        break;
                    }
                }
                if (!clickedAny) break;
            }

            if (matched == 0)
            {
                warnings.Add($"No se encontró la opción '{categoryLabel}' en el filtro Tipo de acceso.");
                return null;
            }

            await popup.Locator("text=Tipo de acceso").First.ClickAsync();
            await popup.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Aplicar filtro" }).ClickAsync();
            await WaitForDashboardReadyAsync(page, ct);
            await SwitchToTabAsync(page, "Recursos", ct);
            await DownloadRankingCsvAsync(page, destPath, ct);
            return destPath;
        }
        catch (Exception ex)
        {
            warnings.Add($"No se pudo descargar el filtro '{categoryLabel}' ({ex.Message}); se usará la clasificación de respaldo.");
            return null;
        }
    }

    private static async Task ClearAllFiltersIfVisibleAsync(IPage page, CancellationToken ct)
    {
        var clearBtn = page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Limpiar todos", Exact = true }).First;
        if (await clearBtn.IsVisibleAsync())
        {
            await clearBtn.ClickAsync();
            await WaitForDashboardReadyAsync(page, ct);
        }
    }

    private static async Task WaitForDashboardReadyAsync(IPage page, CancellationToken ct)
    {
        await page.WaitForTimeoutAsync(500);
        for (int i = 0; i < 35; i++)
        {
            ct.ThrowIfCancellationRequested();
            if (!await page.EvaluateAsync<bool>("() => (document.body.innerText || '').includes('Cargando datos')")) break;
            await page.WaitForTimeoutAsync(400);
        }
        await page.WaitForTimeoutAsync(350);
    }

    private static void Report(IProgress<ProgressUpdate>? progress, int pct, string stage, string log) =>
        progress?.Report(new ProgressUpdate(pct, stage, log));
}
