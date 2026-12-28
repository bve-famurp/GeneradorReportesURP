using System.Globalization;
using System.Net;
using System.Text;
using GeneradorReportesURP.Models;

namespace GeneradorReportesURP.Services;

public sealed class ChartSvgBuilder
{
    private static readonly string[] Palette12 =
    [
        "#5B9BD5", "#ED7D31", "#A5A5A5", "#FFC000",
        "#4472C4", "#70AD47", "#255E91", "#9E480E",
        "#636363", "#997300", "#264478", "#43682B"
    ];

    public string BuildUsageTypeStackedBar(ConsolidatedReportData data)
    {
        var months = data.Months;
        var totals = months.Select(data.GetMonthTotals).ToList();
        var maxVal = Math.Max(10, totals.Max(t => t.Total));
        int step = NiceStep(maxVal);
        int yMax = ((maxVal + step - 1) / step) * step;

        const double W = 680, H = 330;
        const double plotL = 62, plotR = 656, plotT = 46, plotB = 266;
        double plotW = plotR - plotL, plotH = plotB - plotT;

        var sb = new StringBuilder();
        sb.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {W} {H}\" width=\"100%\" style=\"background:#fff;border:1px solid #BFBFBF;\">");
        sb.Append($"<text x=\"{F(W / 2)}\" y=\"26\" text-anchor=\"middle\" font-family=\"Segoe UI,Arial,sans-serif\" font-size=\"15\" fill=\"#595959\">Tipo de Uso por Mes</text>");

        for (int v = 0; v <= yMax; v += step)
        {
            double y = plotB - (v / (double)yMax) * plotH;
            sb.Append($"<line x1=\"{F(plotL)}\" y1=\"{F(y)}\" x2=\"{F(plotR)}\" y2=\"{F(y)}\" stroke=\"#D9D9D9\" stroke-width=\"1\"/>");
            sb.Append($"<text x=\"{F(plotL - 8)}\" y=\"{F(y + 4)}\" text-anchor=\"end\" font-family=\"Segoe UI,Arial,sans-serif\" font-size=\"11\" fill=\"#595959\">{v}</text>");
        }

        double slot = plotW / Math.Max(1, months.Count);
        double barW = Math.Min(54, slot * 0.44);

        for (int i = 0; i < months.Count; i++)
        {
            var m = totals[i];
            double cx = plotL + slot * (i + 0.5);
            double x = cx - barW / 2;
            double curY = plotB;

            DrawBarSeg(sb, x, barW, ref curY, m.Sesiones, yMax, plotH, "#5B9BD5");
            DrawBarSeg(sb, x, barW, ref curY, m.Busquedas, yMax, plotH, "#ED7D31");
            DrawBarSeg(sb, x, barW, ref curY, m.Descargas, yMax, plotH, "#A5A5A5");

            var lbl = WebUtility.HtmlEncode(SpanishMonths.GetName(months[i]));
            sb.Append($"<text x=\"{F(cx)}\" y=\"{F(plotB + 18)}\" text-anchor=\"middle\" font-family=\"Segoe UI,Arial,sans-serif\" font-size=\"11\" fill=\"#595959\">{lbl}</text>");
        }

        // Bottom horizontal legend
        DrawHorizontalLegend(sb, 200, 308, [("#5B9BD5", "Sesiones"), ("#ED7D31", "Búsquedas"), ("#A5A5A5", "Descargas")]);
        sb.Append("</svg>");
        return sb.ToString();
    }

    public string BuildResourceStackedBar(ConsolidatedReportData data)
    {
        var months = data.Months;
        var groups = BuildTopGroups(data, 11);
        var maxVal = Math.Max(10, months.Select(m => data.GetMonthTotals(m).Total).Max());
        int step = NiceStep(maxVal);
        int yMax = ((maxVal + step - 1) / step) * step;

        const double W = 740, H = 370;
        const double plotL = 68, plotR = 505, plotT = 44, plotB = 324;
        double plotW = plotR - plotL, plotH = plotB - plotT;

        var sb = new StringBuilder();
        sb.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {W} {H}\" width=\"100%\" style=\"background:#fff;border:1px solid #BFBFBF;\">");
        sb.Append($"<text x=\"{F((plotL + plotR) / 2 + 40)}\" y=\"25\" text-anchor=\"middle\" font-family=\"Segoe UI,Arial,sans-serif\" font-size=\"15\" fill=\"#595959\">Recurso por Mes</text>");
        sb.Append($"<text x=\"18\" y=\"{F((plotT + plotB) / 2)}\" text-anchor=\"middle\" font-family=\"Segoe UI,Arial,sans-serif\" font-size=\"11.5\" fill=\"#595959\" transform=\"rotate(-90 18 {F((plotT + plotB) / 2)})\">Recurso usado</text>");
        sb.Append($"<text x=\"{F((plotL + plotR) / 2)}\" y=\"358\" text-anchor=\"middle\" font-family=\"Segoe UI,Arial,sans-serif\" font-size=\"11.5\" fill=\"#595959\">Mes</text>");

        for (int v = 0; v <= yMax; v += step)
        {
            double y = plotB - (v / (double)yMax) * plotH;
            sb.Append($"<line x1=\"{F(plotL)}\" y1=\"{F(y)}\" x2=\"{F(plotR)}\" y2=\"{F(y)}\" stroke=\"#D9D9D9\" stroke-width=\"1\"/>");
            sb.Append($"<text x=\"{F(plotL - 8)}\" y=\"{F(y + 4)}\" text-anchor=\"end\" font-family=\"Segoe UI,Arial,sans-serif\" font-size=\"10.5\" fill=\"#595959\">{v}</text>");
        }

        double slot = plotW / Math.Max(1, months.Count);
        double barW = Math.Min(44, slot * 0.45);

        for (int mi = 0; mi < months.Count; mi++)
        {
            int month = months[mi];
            double cx = plotL + slot * (mi + 0.5);
            double x = cx - barW / 2;
            double curY = plotB;

            for (int gi = 0; gi < groups.Count; gi++)
            {
                int val = groups[gi].MonthlyTotals.GetValueOrDefault(month, 0);
                DrawBarSeg(sb, x, barW, ref curY, val, yMax, plotH, Palette12[gi % Palette12.Length]);
            }

            var lbl = WebUtility.HtmlEncode(SpanishMonths.GetName(month));
            sb.Append($"<text x=\"{F(cx)}\" y=\"{F(plotB + 17)}\" text-anchor=\"middle\" font-family=\"Segoe UI,Arial,sans-serif\" font-size=\"10.5\" fill=\"#595959\">{lbl}</text>");
        }

        // Right vertical legend (reversed to match bottom-to-top stacking like Excel)
        double ly = 64;
        for (int gi = groups.Count - 1; gi >= 0; gi--)
        {
            var color = Palette12[gi % Palette12.Length];
            var name = WebUtility.HtmlEncode(Truncate(groups[gi].Label, 30));
            sb.Append($"<rect x=\"524\" y=\"{F(ly - 8)}\" width=\"9\" height=\"9\" fill=\"{color}\"/>");
            sb.Append($"<text x=\"539\" y=\"{F(ly)}\" font-family=\"Segoe UI,Arial,sans-serif\" font-size=\"10\" fill=\"#595959\">{name}</text>");
            ly += 21.5;
        }

        sb.Append("</svg>");
        return sb.ToString();
    }

    public string BuildResourcesPie(ConsolidatedReportData data)
    {
        var groups = BuildTopGroups(data, 11);
        var start = SpanishMonths.GetName(data.Months[0]);
        var end = SpanishMonths.GetName(data.Months[^1]);
        var title = data.Months.Count == 1
            ? $"Uso de Recursos de {start}"
            : $"Uso de Recursos de {start} a {end}";

        var slices = groups.Select((g, i) => (g.Label, g.Total, Palette12[i % Palette12.Length])).ToList();
        return BuildPieSvg(title, slices, 740, 365, 225, 198, 128, 465, minPctBadge: 1.5, decimals: 0);
    }

    public string BuildAccessPie(ConsolidatedReportData data)
    {
        var slices = new List<(string Label, int Value, string Color)>
        {
            ("Suscripción", data.GetAccessTotal(AccessCategory.Suscripcion), "#5B9BD5"),
            ("Acceso Abierto", data.GetAccessTotal(AccessCategory.AccesoAbierto), "#ED7D31"),
            ("Libre", data.GetAccessTotal(AccessCategory.Libre), "#70AD47")
        }.Where(s => s.Value > 0).ToList();

        return BuildPieSvg(
            "Representación de Uso entre recursos Suscritos, Acceso Abierto y Libres",
            slices, 660, 290, 215, 165, 96, 395, minPctBadge: 0.5, decimals: 1);
    }

    private static string BuildPieSvg(
        string title,
        List<(string Label, int Value, string Color)> slices,
        double W, double H, double cx, double cy, double r, double legendX,
        double minPctBadge, int decimals)
    {
        double sum = Math.Max(1, slices.Sum(s => s.Value));
        var sb = new StringBuilder();
        sb.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {W} {H}\" width=\"100%\" style=\"background:#fff;border:1px solid #BFBFBF;\">");
        sb.Append($"<text x=\"{F(W / 2)}\" y=\"28\" text-anchor=\"middle\" font-family=\"Segoe UI,Arial,sans-serif\" font-size=\"14.5\" font-weight=\"bold\" fill=\"#404040\">{WebUtility.HtmlEncode(title)}</text>");

        var badges = new StringBuilder();
        double angle = -Math.PI / 2.0;

        foreach (var (label, val, color) in slices)
        {
            if (val <= 0) continue;
            double frac = val / sum;
            double sweep = frac * 2.0 * Math.PI;
            double endAngle = angle + sweep;

            if (frac >= 0.9999)
            {
                sb.Append($"<circle cx=\"{F(cx)}\" cy=\"{F(cy)}\" r=\"{F(r)}\" fill=\"{color}\"/>");
            }
            else
            {
                double x1 = cx + r * Math.Cos(angle), y1 = cy + r * Math.Sin(angle);
                double x2 = cx + r * Math.Cos(endAngle), y2 = cy + r * Math.Sin(endAngle);
                int largeArc = sweep > Math.PI ? 1 : 0;
                sb.Append($"<path d=\"M {F(cx)} {F(cy)} L {F(x1)} {F(y1)} A {F(r)} {F(r)} 0 {largeArc} 1 {F(x2)} {F(y2)} Z\" fill=\"{color}\"/>");
            }

            double pct = frac * 100.0;
            if (pct >= minPctBadge)
            {
                double mid = angle + sweep / 2.0;
                double dist = pct < 4.5 ? r * 0.78 : r * 0.68;
                double bx = cx + dist * Math.Cos(mid), by = cy + dist * Math.Sin(mid);
                string txt = decimals == 0 ? $"{Math.Round(pct):0}%" : $"{pct.ToString("0.0", CultureInfo.InvariantCulture)}%";
                double bw = txt.Length * 6.5 + 10;
                badges.Append($"<rect x=\"{F(bx - bw / 2)}\" y=\"{F(by - 9)}\" width=\"{F(bw)}\" height=\"17\" rx=\"3\" fill=\"#2F353B\" fill-opacity=\"0.92\"/>");
                badges.Append($"<text x=\"{F(bx)}\" y=\"{F(by + 3.5)}\" text-anchor=\"middle\" font-family=\"Segoe UI,Arial,sans-serif\" font-size=\"9.5\" font-weight=\"bold\" fill=\"#FFFFFF\">{txt}</text>");
            }

            angle = endAngle;
        }

        sb.Append(badges);

        double ly = Math.Max(66, cy - (slices.Count * 21) / 2.0);
        foreach (var (label, _, color) in slices)
        {
            sb.Append($"<rect x=\"{F(legendX)}\" y=\"{F(ly - 8)}\" width=\"9\" height=\"9\" fill=\"{color}\"/>");
            sb.Append($"<text x=\"{F(legendX + 15)}\" y=\"{F(ly)}\" font-family=\"Segoe UI,Arial,sans-serif\" font-size=\"10.5\" fill=\"#595959\">{WebUtility.HtmlEncode(Truncate(label, 30))}</text>");
            ly += 21.5;
        }

        sb.Append("</svg>");
        return sb.ToString();
    }

    private static List<ResourceGroup> BuildTopGroups(ConsolidatedReportData data, int topN)
    {
        var ordered = data.Resources.OrderByDescending(r => r.Total).ToList();
        var top = ordered.Take(topN).Select(r => new ResourceGroup(
            r.Name, r.Total, data.Months.ToDictionary(m => m, m => r.Monthly.GetValueOrDefault(m, UsageMetrics.Zero).Total))).ToList();

        var rest = ordered.Skip(topN).ToList();
        if (rest.Count > 0)
        {
            var restMonthly = data.Months.ToDictionary(
                m => m,
                m => rest.Sum(r => r.Monthly.GetValueOrDefault(m, UsageMetrics.Zero).Total));
            top.Add(new ResourceGroup($"Otros ({rest.Count} recursos)", rest.Sum(r => r.Total), restMonthly));
        }

        return top;
    }

    private static void DrawBarSeg(StringBuilder sb, double x, double w, ref double curY, int val, int yMax, double plotH, string color)
    {
        if (val <= 0) return;
        double h = (val / (double)yMax) * plotH;
        curY -= h;
        sb.Append($"<rect x=\"{F(x)}\" y=\"{F(curY)}\" width=\"{F(w)}\" height=\"{F(h)}\" fill=\"{color}\"/>");
    }

    private static void DrawHorizontalLegend(StringBuilder sb, double startX, double y, (string Color, string Label)[] items)
    {
        double x = startX;
        foreach (var (color, label) in items)
        {
            sb.Append($"<rect x=\"{F(x)}\" y=\"{F(y - 9)}\" width=\"10\" height=\"10\" fill=\"{color}\"/>");
            sb.Append($"<text x=\"{F(x + 15)}\" y=\"{F(y)}\" font-family=\"Segoe UI,Arial,sans-serif\" font-size=\"11\" fill=\"#595959\">{WebUtility.HtmlEncode(label)}</text>");
            x += 95;
        }
    }

    private static int NiceStep(int maxVal)
    {
        double raw = maxVal / 5.0;
        double mag = Math.Pow(10, Math.Floor(Math.Log10(Math.Max(1, raw))));
        double norm = raw / mag;
        double nice = norm <= 1 ? 1 : norm <= 2 ? 2 : norm <= 5 ? 5 : 10;
        return Math.Max(1, (int)(nice * mag));
    }

    private static string Truncate(string s, int max) => s.Length <= max ? s : s[..(max - 1)] + "…";
    private static string F(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);

    private sealed record ResourceGroup(string Label, int Total, Dictionary<int, int> MonthlyTotals);
}
