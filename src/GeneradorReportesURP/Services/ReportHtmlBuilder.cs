using System.Globalization;
using System.Net;
using System.Text;
using GeneradorReportesURP.Models;

namespace GeneradorReportesURP.Services;

public sealed class ReportHtmlBuilder
{
    private readonly ChartSvgBuilder _charts = new();
    private readonly HeatmapSvgBuilder _heatmaps = new();

    public string BuildHtml(ConsolidatedReportData data, ReportOptions options, AppConfig config)
    {
        var sb = new StringBuilder(32768);
        var watermark = E(config.WatermarkText);
        var startName = SpanishMonths.GetName(options.StartMonth);
        var endName = SpanishMonths.GetName(options.EndMonth);
        int lastDay = DateTime.DaysInMonth(options.Year, options.EndMonth);
        string dateDesc = options.StartMonth == options.EndMonth
            ? $"Los siguientes cuadros abarcan el mes de {startName} (hasta el día {lastDay}) del {options.Year}."
            : $"Los siguientes cuadros abarcan desde el mes de {startName} hasta el día {lastDay} de {endName} del {options.Year}.";

        sb.Append("""
        <!DOCTYPE html>
        <html lang="es">
        <head>
        <meta charset="UTF-8" />
        <style>
          @page { size: A4; margin: 22mm 18mm 22mm 18mm; }
          * { box-sizing: border-box; -webkit-print-color-adjust: exact; print-color-adjust: exact; }
          body { font-family: "Segoe UI", Arial, Helvetica, sans-serif; color: #111; margin: 0; padding: 0; font-size: 9.5pt; }
          .watermark { position: fixed; top: 50%; left: 50%; transform: translate(-50%, -50%) rotate(-45deg); font-size: 112pt; color: rgba(210,210,210,0.42); font-weight: 400; letter-spacing: 0.04em; z-index: -1; pointer-events: none; white-space: nowrap; }
          .page-break { page-break-before: always; break-before: page; }
          .main-title { text-align: center; font-size: 13.5pt; font-weight: 700; text-decoration: underline; margin: 4px 0 8px 0; line-height: 1.3; }
          .sub-title { text-align: center; font-size: 10.5pt; margin: 0 0 10px 0; }
          .desc { font-size: 9.8pt; margin: 0 0 12px 0; }
          .section-box { border: 2px solid #000; background: #fff; text-align: center; font-weight: 700; font-size: 10.5pt; padding: 9px 10px; margin-bottom: 12px; }
          table.rpt { width: 100%; border-collapse: collapse; margin-bottom: 14px; }
          table.rpt thead { display: table-header-group; }
          table.rpt tr { page-break-inside: avoid; break-inside: avoid; }
          table.rpt th { background: #3A3838; color: #fff; font-weight: 700; padding: 4.5px 6px; font-size: 9pt; text-align: right; }
          table.rpt th.left { text-align: left; }
          table.rpt td { padding: 4px 6px; border-bottom: 0.5px solid #E5E5E5; font-size: 9pt; text-align: right; }
          table.rpt td.left { text-align: left; }
          table.rpt tr.alt td { background: #FAFAFA; }
          table.rpt tr.sub td { background: #D9D9D9; font-weight: 700; }
          table.rpt tr.total td { background: #3A3838; color: #fff; font-weight: 700; border-bottom: none; }
          table.compact th, table.compact td { padding: 1.8px 5px; font-size: 7.2pt; line-height: 1.15; }
          table.detail th, table.detail td { padding: 1.9px 5px; font-size: 7.4pt; line-height: 1.18; }
          .chart-wrap { margin: 10px 0 14px 0; text-align: center; }
          .contact-wrap { padding-top: 18px; font-size: 10pt; line-height: 1.65; }
          .contact-head { font-weight: 700; text-decoration: underline; margin-top: 18px; }
          .contact-mail { color: #0563C1; text-decoration: underline; }
          .contact-brand { color: #6A8E4E; font-weight: 700; font-size: 11pt; margin-top: 26px; }
          .contact-tel { color: #7F7F7F; font-weight: 700; font-size: 10.5pt; }
        </style>
        </head>
        <body>
        """);

        if (!string.IsNullOrEmpty(watermark))
            sb.Append($"<div class=\"watermark\">{watermark}</div>");

        // PAGE 1: Cover + Table 1 + Chart 1
        sb.Append($"<div class=\"main-title\">{E(options.BuildTitle())}</div>");
        sb.Append($"<div class=\"sub-title\">{E(config.InstitutionName)}</div>");
        sb.Append($"<p class=\"desc\">{E(dateDesc)}</p>");
        sb.Append("<div class=\"section-box\">Estadística por tipo de uso según mes</div>");
        AppendTable1(sb, data);
        sb.Append($"<div class=\"chart-wrap\" style=\"max-width:92%;margin-left:0;\">{_charts.BuildUsageTypeStackedBar(data)}</div>");

        // PAGE 2: Table 2 (All resources by month)
        sb.Append("<div class=\"page-break\"></div>");
        sb.Append("<div class=\"section-box\">Estadística de recursos usados según mes</div>");
        AppendTable2(sb, data);

        // PAGE 3: Charts 2 & 3
        sb.Append("<div class=\"page-break\"></div>");
        sb.Append("<div class=\"section-box\">Gráficos comparativos de uso por recurso</div>");
        sb.Append($"<div class=\"chart-wrap\">{_charts.BuildResourceStackedBar(data)}</div>");
        sb.Append($"<div class=\"chart-wrap\">{_charts.BuildResourcesPie(data)}</div>");

        // PAGE 4+: Table 4 (Access type) + Chart 4
        sb.Append("<div class=\"page-break\"></div>");
        sb.Append("<div class=\"section-box\">Estadística de recursos según tipo de suscripción</div>");
        AppendTable4(sb, data);
        sb.Append($"<div class=\"chart-wrap\" style=\"max-width:86%;margin:12px auto;\">{_charts.BuildAccessPie(data)}</div>");

        // DETAILED TABLE 5 (Resource x Month x Usage Type)
        sb.Append("<div class=\"page-break\"></div>");
        sb.Append("<div class=\"section-box\">Estadística de recurso usado según mes, diferenciado por el tipo de uso de recurso</div>");
        AppendTable5(sb, data);

        // OPTIONAL HEATMAPS PAGE
        if (options.IncludeHeatmaps && data.Heatmaps is not null && (data.Heatmaps.HasHourData || data.Heatmaps.HasMonthData))
        {
            sb.Append("<div class=\"page-break\"></div>");
            sb.Append("<div class=\"section-box\">Frecuencia de uso por horarios y fechas</div>");
            if (data.Heatmaps.HasHourData)
                sb.Append($"<div class=\"chart-wrap\">{_heatmaps.BuildHourByDaySvg(data.Heatmaps)}</div>");
            if (data.Heatmaps.HasMonthData)
                sb.Append($"<div class=\"chart-wrap\">{_heatmaps.BuildMonthByDaySvg(data.Heatmaps, data.Months, data.Year)}</div>");
        }

        // FINAL PAGE: CONTACT
        sb.Append("<div class=\"page-break\"></div>");
        AppendContactPage(sb, options, config);

        sb.Append("</body></html>");
        return sb.ToString();
    }

    private static void AppendTable1(StringBuilder sb, ConsolidatedReportData data)
    {
        sb.Append("<table class=\"rpt\"><thead><tr><th class=\"left\">Mes</th><th>Sesiones</th><th>Búsquedas</th><th>Descargas</th><th>Total</th></tr></thead><tbody>");
        foreach (var m in data.Months)
        {
            var t = data.GetMonthTotals(m);
            sb.Append($"<tr><td class=\"left\">{E(SpanishMonths.GetName(m))}</td><td>{N(t.Sesiones)}</td><td>{N(t.Busquedas)}</td><td>{N(t.Descargas)}</td><td>{N(t.Total)}</td></tr>");
        }
        var g = data.GrandTotals;
        sb.Append($"<tr class=\"total\"><td class=\"left\">Total</td><td>{N(g.Sesiones)}</td><td>{N(g.Busquedas)}</td><td>{N(g.Descargas)}</td><td>{N(g.Total)}</td></tr>");
        sb.Append("</tbody></table>");
    }

    private static void AppendTable2(StringBuilder sb, ConsolidatedReportData data)
    {
        string cls = data.Resources.Count > 22 ? "rpt compact" : "rpt";
        sb.Append($"<table class=\"{cls}\"><thead><tr><th class=\"left\">Recursos</th>");
        foreach (var m in data.Months) sb.Append($"<th>{E(SpanishMonths.GetName(m))}</th>");
        sb.Append("<th>Total</th></tr></thead><tbody>");

        for (int i = 0; i < data.Resources.Count; i++)
        {
            var r = data.Resources[i];
            sb.Append(i % 2 == 1 ? "<tr class=\"alt\">" : "<tr>");
            sb.Append($"<td class=\"left\">{E(r.Name)}</td>");
            foreach (var m in data.Months)
                sb.Append($"<td>{N(r.Monthly.GetValueOrDefault(m, UsageMetrics.Zero).Total)}</td>");
            sb.Append($"<td>{N(r.Total)}</td></tr>");
        }

        sb.Append("<tr class=\"total\"><td class=\"left\">Total</td>");
        foreach (var m in data.Months) sb.Append($"<td>{N(data.GetMonthTotals(m).Total)}</td>");
        sb.Append($"<td>{N(data.GrandTotals.Total)}</td></tr></tbody></table>");
    }

    private static void AppendTable4(StringBuilder sb, ConsolidatedReportData data)
    {
        string cls = data.Resources.Count > 20 ? "rpt compact" : "rpt";
        sb.Append($"<table class=\"{cls}\"><thead><tr><th class=\"left\">Recurso</th><th class=\"left\">Acceso</th><th>Usos</th></tr></thead><tbody>");

        AccessCategory[] order = [AccessCategory.Suscripcion, AccessCategory.AccesoAbierto, AccessCategory.Libre];
        foreach (var cat in order)
        {
            var group = data.Resources.Where(r => r.Access == cat).ToList();
            if (group.Count == 0) continue;

            foreach (var r in group)
                sb.Append($"<tr><td class=\"left\">{E(r.Name)}</td><td class=\"left\">{E(cat.ToDisplayName())}</td><td>{N(r.Total)}</td></tr>");

            sb.Append($"<tr class=\"sub\"><td class=\"left\">{E(cat.ToDisplayName())} Total</td><td class=\"left\"></td><td>{N(group.Sum(r => r.Total))}</td></tr>");
        }

        sb.Append($"<tr class=\"total\"><td class=\"left\">Total</td><td class=\"left\"></td><td>{N(data.GrandTotals.Total)}</td></tr></tbody></table>");
    }

    private static void AppendTable5(StringBuilder sb, ConsolidatedReportData data)
    {
        sb.Append("<table class=\"rpt detail\"><thead><tr><th class=\"left\">Recurso</th><th class=\"left\">Tipo de uso</th>");
        foreach (var m in data.Months) sb.Append($"<th>{E(SpanishMonths.GetName(m))}</th>");
        sb.Append("<th>Total</th></tr></thead><tbody>");

        foreach (var r in data.Resources)
        {
            AppendDetailRow(sb, r.Name, "Sesiones", data.Months.Select(m => r.Monthly.GetValueOrDefault(m, UsageMetrics.Zero).Sesiones), r.TotalSesiones);
            AppendDetailRow(sb, "", "Búsquedas", data.Months.Select(m => r.Monthly.GetValueOrDefault(m, UsageMetrics.Zero).Busquedas), r.TotalBusquedas);
            AppendDetailRow(sb, "", "Descargas", data.Months.Select(m => r.Monthly.GetValueOrDefault(m, UsageMetrics.Zero).Descargas), r.TotalDescargas);

            sb.Append($"<tr class=\"sub\"><td class=\"left\">{E(r.Name)} Total</td><td class=\"left\"></td>");
            foreach (var m in data.Months) sb.Append($"<td>{N(r.Monthly.GetValueOrDefault(m, UsageMetrics.Zero).Total)}</td>");
            sb.Append($"<td>{N(r.Total)}</td></tr>");
        }

        sb.Append("<tr class=\"total\"><td class=\"left\">Total</td><td class=\"left\"></td>");
        foreach (var m in data.Months) sb.Append($"<td>{N(data.GetMonthTotals(m).Total)}</td>");
        sb.Append($"<td>{N(data.GrandTotals.Total)}</td></tr></tbody></table>");
    }

    private static void AppendDetailRow(StringBuilder sb, string resName, string usageLabel, IEnumerable<int> vals, int total)
    {
        sb.Append($"<tr><td class=\"left\">{E(resName)}</td><td class=\"left\">{E(usageLabel)}</td>");
        foreach (var v in vals) sb.Append($"<td>{N(v)}</td>");
        sb.Append($"<td>{N(total)}</td></tr>");
    }

    private static void AppendContactPage(StringBuilder sb, ReportOptions options, AppConfig config)
    {
        sb.Append("<div class=\"contact-wrap\">");
        sb.Append("<div><strong>Contacto:</strong></div>");
        sb.Append($"<div class=\"contact-head\">{E(config.DefaultHeadRole)}:</div>");
        sb.Append($"<div>{E(config.DefaultHeadName)}</div>");
        if (!string.IsNullOrWhiteSpace(config.DefaultHeadEmail))
            sb.Append($"<div class=\"contact-mail\">{E(config.DefaultHeadEmail)}</div>");

        if (options.HasCustomAuthor)
        {
            var roleHeading = string.IsNullOrWhiteSpace(options.AuthorRole)
                ? "Autor del reporte"
                : "Personal de Soporte e Informática";
            sb.Append($"<div class=\"contact-head\">{E(roleHeading)}:</div>");
            var line = string.IsNullOrWhiteSpace(options.AuthorRole)
                ? $"{options.AuthorName.Trim()} – autor del reporte"
                : $"{options.AuthorName.Trim()} ({options.AuthorRole.Trim()}) – autor del reporte";
            sb.Append($"<div>{E(line)}</div>");
            if (!string.IsNullOrWhiteSpace(options.AuthorEmail))
                sb.Append($"<div class=\"contact-mail\">{E(options.AuthorEmail.Trim())}</div>");
        }

        sb.Append($"<div class=\"contact-brand\">{E(config.ContactLibraryName)}</div>");
        sb.Append($"<div class=\"contact-tel\">{E(config.ContactPhone)}</div>");
        sb.Append("</div>");
    }

    private static string E(string? s) => WebUtility.HtmlEncode(s ?? string.Empty);
    private static string N(int v) => v.ToString("N0", CultureInfo.InvariantCulture);
}
