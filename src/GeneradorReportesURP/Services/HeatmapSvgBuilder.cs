using System.Globalization;
using System.Net;
using System.Text;
using GeneradorReportesURP.Models;

namespace GeneradorReportesURP.Services;

public sealed class HeatmapSvgBuilder
{
    public string BuildHourByDaySvg(HeatmapData data)
    {
        int maxVal = Math.Max(4, data.HourByDay.Cast<int>().Max());
        int t1 = (int)Math.Floor(maxVal * 0.25);
        int t2 = (int)Math.Floor(maxVal * 0.50);
        int t3 = (int)Math.Floor(maxVal * 0.76);

        const double W = 740, H = 310;
        const double gridL = 56, gridT = 60, cellW = 27.6, cellH = 28.5, gap = 2.0;

        var sb = new StringBuilder();
        sb.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {W} {H}\" width=\"100%\" style=\"background:#fff;border:1px solid #D1D5DB;\">");
        sb.Append("<text x=\"20\" y=\"25\" font-family=\"Segoe UI,Arial,sans-serif\" font-size=\"13.5\" font-weight=\"bold\" fill=\"#1F2937\">Frecuencia de uso - Hora del día x día de la semana</text>");
        sb.Append("<text x=\"20\" y=\"42\" font-family=\"Segoe UI,Arial,sans-serif\" font-size=\"10\" fill=\"#6B7280\">Año actual · Sin filtros del tablero · Suma de las 3 transacciones.</text>");

        for (int r = 0; r < data.DayLabels.Length && r < data.HourByDay.GetLength(0); r++)
        {
            double y = gridT + r * cellH;
            sb.Append($"<text x=\"{F(gridL - 8)}\" y=\"{F(y + cellH / 2 + 3.5)}\" text-anchor=\"end\" font-family=\"Segoe UI,Arial,sans-serif\" font-size=\"10\" font-weight=\"bold\" fill=\"#6B7280\">{WebUtility.HtmlEncode(data.DayLabels[r])}</text>");

            for (int c = 0; c < 24; c++)
            {
                int v = data.HourByDay[r, c];
                double x = gridL + c * cellW;
                var (fill, textCol) = GetHourColor(v, t1, t2, t3);

                sb.Append($"<rect x=\"{F(x)}\" y=\"{F(y)}\" width=\"{F(cellW - gap)}\" height=\"{F(cellH - gap)}\" fill=\"{fill}\"/>");
                if (v > 0)
                {
                    sb.Append($"<text x=\"{F(x + (cellW - gap) / 2)}\" y=\"{F(y + (cellH - gap) / 2 + 3.2)}\" text-anchor=\"middle\" font-family=\"Segoe UI,Arial,sans-serif\" font-size=\"8.8\" font-weight=\"bold\" fill=\"{textCol}\">{v}</text>");
                }
            }
        }

        for (int c = 0; c < 24; c++)
        {
            double cx = gridL + c * cellW + (cellW - gap) / 2;
            sb.Append($"<text x=\"{F(cx)}\" y=\"{F(gridT + 7 * cellH + 14)}\" text-anchor=\"middle\" font-family=\"Segoe UI,Arial,sans-serif\" font-size=\"9.5\" fill=\"#4B5563\">{c}</text>");
        }

        DrawLegend(sb, 105, 294,
        [
            ("#F2F6FC", $"Bajo: 0 - {t1}"),
            ("#4C8BF5", $"Medio: {t1 + 1} - {t2}"),
            ("#2956D4", $"Alto: {t2 + 1} - {t3}"),
            ("#37475A", $"Muy alto: {t3 + 1} - {maxVal}")
        ], spacing: 140);

        sb.Append("</svg>");
        return sb.ToString();
    }

    public string BuildMonthByDaySvg(HeatmapData data, IReadOnlyList<int> selectedMonths, int year)
    {
        var rowIndices = new List<(int RowIdx, int MonthNum)>();
        for (int i = 0; i < data.MonthNumbers.Length && i < data.MonthByDay.GetLength(0); i++)
        {
            if (selectedMonths.Contains(data.MonthNumbers[i]))
                rowIndices.Add((i, data.MonthNumbers[i]));
        }

        if (rowIndices.Count == 0)
        {
            for (int i = 0; i < data.MonthNumbers.Length && i < data.MonthByDay.GetLength(0); i++)
                rowIndices.Add((i, data.MonthNumbers[i]));
        }

        int maxVal = 4;
        foreach (var (r, _) in rowIndices)
        {
            for (int d = 0; d < 31; d++)
                maxVal = Math.Max(maxVal, data.MonthByDay[r, d]);
        }

        int t1 = Math.Max(1, (int)Math.Floor(maxVal * 0.25));
        int t2 = Math.Max(t1 + 1, (int)Math.Floor(maxVal * 0.50));
        int t3 = Math.Max(t2 + 1, (int)Math.Floor(maxVal * 0.75));

        int rows = Math.Max(1, rowIndices.Count);
        const double W = 740;
        const double gridL = 56, gridT = 60, cellW = 21.4, cellH = 26.5, gap = 1.6;
        double H = gridT + rows * cellH + 62;

        var startName = SpanishMonths.GetName(selectedMonths[0]);
        var endName = SpanishMonths.GetName(selectedMonths[^1]);
        var rangeLbl = selectedMonths.Count == 1 ? $"{startName} {year}" : $"{startName} - {endName} {year}";

        var sb = new StringBuilder();
        sb.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {W} {F(H)}\" width=\"100%\" style=\"background:#fff;border:1px solid #D1D5DB;\">");
        sb.Append($"<text x=\"20\" y=\"25\" font-family=\"Segoe UI,Arial,sans-serif\" font-size=\"13.5\" font-weight=\"bold\" fill=\"#1F2937\">Frecuencia de uso - Mes x fecha ({WebUtility.HtmlEncode(rangeLbl)})</text>");
        sb.Append("<text x=\"20\" y=\"42\" font-family=\"Segoe UI,Arial,sans-serif\" font-size=\"9.8\" fill=\"#6B7280\">Días en el eje X, meses en el eje Y · Suma de las 3 transacciones.</text>");

        for (int idx = 0; idx < rowIndices.Count; idx++)
        {
            var (srcRow, monthNum) = rowIndices[idx];
            double y = gridT + idx * cellH;
            var mShort = WebUtility.HtmlEncode(SpanishMonths.GetShortName(monthNum));
            sb.Append($"<text x=\"{F(gridL - 8)}\" y=\"{F(y + cellH / 2 + 3.5)}\" text-anchor=\"end\" font-family=\"Segoe UI,Arial,sans-serif\" font-size=\"10\" font-weight=\"bold\" fill=\"#6B7280\">{mShort}</text>");

            for (int d = 0; d < 31; d++)
            {
                int v = data.MonthByDay[srcRow, d];
                double x = gridL + d * cellW;
                var (fill, textCol) = GetMonthColor(v, t1, t2, t3);

                sb.Append($"<rect x=\"{F(x)}\" y=\"{F(y)}\" width=\"{F(cellW - gap)}\" height=\"{F(cellH - gap)}\" fill=\"{fill}\"/>");
                if (v > 0)
                {
                    sb.Append($"<text x=\"{F(x + (cellW - gap) / 2)}\" y=\"{F(y + (cellH - gap) / 2 + 3.0)}\" text-anchor=\"middle\" font-family=\"Segoe UI,Arial,sans-serif\" font-size=\"7.6\" font-weight=\"bold\" fill=\"{textCol}\">{v}</text>");
                }
            }
        }

        for (int d = 0; d < 31; d++)
        {
            double cx = gridL + d * cellW + (cellW - gap) / 2;
            sb.Append($"<text x=\"{F(cx)}\" y=\"{F(gridT + rows * cellH + 14)}\" text-anchor=\"middle\" font-family=\"Segoe UI,Arial,sans-serif\" font-size=\"8.8\" fill=\"#4B5563\">{d + 1}</text>");
        }

        sb.Append($"<text x=\"{F(gridL + 15.5 * cellW)}\" y=\"{F(gridT + rows * cellH + 29)}\" text-anchor=\"middle\" font-family=\"Segoe UI,Arial,sans-serif\" font-size=\"9.5\" font-weight=\"bold\" fill=\"#6B7280\">Día del mes</text>");

        DrawLegend(sb, 62, H - 12,
        [
            ("#F9FAFB", "Sin uso"),
            ("#EEF4FD", $"Bajo: 1 - {t1}"),
            ("#3B82F6", $"Medio: {t1 + 1} - {t2}"),
            ("#1D4ED8", $"Alto: {t2 + 1} - {t3}"),
            ("#111827", $"Muy alto: {t3 + 1} - {maxVal}")
        ], spacing: 126);

        sb.Append("</svg>");
        return sb.ToString();
    }

    private static (string Fill, string TextColor) GetHourColor(int v, int t1, int t2, int t3)
    {
        if (v <= t1) return ("#F2F6FC", "#111827");
        if (v <= t2) return ("#4C8BF5", "#FFFFFF");
        if (v <= t3) return ("#2956D4", "#FFFFFF");
        return ("#37475A", "#FFFFFF");
    }

    private static (string Fill, string TextColor) GetMonthColor(int v, int t1, int t2, int t3)
    {
        if (v <= 0) return ("#F9FAFB", "#111827");
        if (v <= t1) return ("#EEF4FD", "#111827");
        if (v <= t2) return ("#3B82F6", "#FFFFFF");
        if (v <= t3) return ("#1D4ED8", "#FFFFFF");
        return ("#111827", "#FFFFFF");
    }

    private static void DrawLegend(StringBuilder sb, double startX, double y, (string Color, string Label)[] items, double spacing)
    {
        double x = startX;
        foreach (var (color, label) in items)
        {
            sb.Append($"<rect x=\"{F(x)}\" y=\"{F(y - 8.5)}\" width=\"10\" height=\"10\" fill=\"{color}\" stroke=\"#D1D5DB\" stroke-width=\"0.6\"/>");
            sb.Append($"<text x=\"{F(x + 14)}\" y=\"{F(y)}\" font-family=\"Segoe UI,Arial,sans-serif\" font-size=\"9.2\" fill=\"#4B5563\">{WebUtility.HtmlEncode(label)}</text>");
            x += spacing;
        }
    }

    private static string F(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);
}
