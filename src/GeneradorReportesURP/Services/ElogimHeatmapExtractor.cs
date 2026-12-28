using System.Text.Json;
using GeneradorReportesURP.Models;
using Microsoft.Playwright;

namespace GeneradorReportesURP.Services;

public sealed class ElogimHeatmapExtractor
{
    public async Task<HeatmapData?> ExtractAsync(IPage dashPage, CancellationToken ct)
    {
        await dashPage.WaitForTimeoutAsync(1200);
        ct.ThrowIfCancellationRequested();

        var json = await dashPage.EvaluateAsync<string>(@"() => {
            const charts = (window.Apex && window.Apex._chartInstances) ? window.Apex._chartInstances : [];
            const extracted = charts.map(c => {
                const cfg = c.chart && c.chart.w && c.chart.w.config ? c.chart.w.config : null;
                if (!cfg || cfg.chart?.type !== 'heatmap') return null;
                return { series: cfg.series || [] };
            }).filter(Boolean);
            return JSON.stringify(extracted);
        }");

        return ParseApexHeatmapJson(json);
    }

    public static HeatmapData? ParseApexHeatmapJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;

        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Array || root.GetArrayLength() == 0)
            return null;

        int[,] hourByDay = new int[7, 24];
        string[] dayLabels = ["Dom", "Sáb", "Vie", "Jue", "Mié", "Mar", "Lun"];
        var monthRows = new List<(int MonthNum, int[] Values)>();

        foreach (var chart in root.EnumerateArray())
        {
            if (!chart.TryGetProperty("series", out var series) || series.ValueKind != JsonValueKind.Array)
                continue;

            int sCount = series.GetArrayLength();
            if (sCount == 7 && LooksLikeWeekdays(series))
            {
                for (int r = 0; r < 7; r++)
                {
                    var s = series[r];
                    var sName = s.GetProperty("name").GetString() ?? dayLabels[r];
                    int targetRow = 6 - r; // ApexCharts renders series bottom-to-top
                    dayLabels[targetRow] = sName;
                    var pts = s.GetProperty("data");
                    for (int c = 0; c < Math.Min(24, pts.GetArrayLength()); c++)
                        hourByDay[targetRow, c] = ReadPointY(pts[c]);
                }
            }
            else if (sCount >= 1 && sCount <= 12)
            {
                for (int r = 0; r < sCount; r++)
                {
                    var s = series[r];
                    int mNum = ParseSpanishShortMonth(s.GetProperty("name").GetString());
                    if (mNum <= 0) continue;
                    var vals = new int[31];
                    var pts = s.GetProperty("data");
                    for (int c = 0; c < Math.Min(31, pts.GetArrayLength()); c++)
                        vals[c] = ReadPointY(pts[c]);
                    monthRows.Add((mNum, vals));
                }
            }
        }

        monthRows = monthRows.OrderBy(x => x.MonthNum).ToList();
        var monthByDay = new int[monthRows.Count, 31];
        for (int r = 0; r < monthRows.Count; r++)
            for (int c = 0; c < 31; c++)
                monthByDay[r, c] = monthRows[r].Values[c];

        return new HeatmapData
        {
            DayLabels = dayLabels,
            HourByDay = hourByDay,
            MonthNumbers = monthRows.Select(x => x.MonthNum).ToArray(),
            MonthByDay = monthByDay
        };
    }

    private static bool LooksLikeWeekdays(JsonElement series)
    {
        var first = (series[0].GetProperty("name").GetString() ?? "").Trim().ToLowerInvariant();
        return first is "lun" or "dom" or "mar" or "mié" or "mie" or "jue" or "vie" or "sáb" or "sab";
    }

    private static int ReadPointY(JsonElement el)
    {
        if (el.ValueKind == JsonValueKind.Number && el.TryGetInt32(out int num)) return num;
        if (el.ValueKind == JsonValueKind.Object && el.TryGetProperty("y", out var yEl) && yEl.TryGetInt32(out int yVal)) return yVal;
        return 0;
    }

    private static int ParseSpanishShortMonth(string? name) => (name ?? "").Trim().ToLowerInvariant() switch
    {
        "ene" or "enero" => 1, "feb" or "febrero" => 2, "mar" or "marzo" => 3, "abr" or "abril" => 4,
        "may" or "mayo" => 5, "jun" or "junio" => 6, "jul" or "julio" => 7, "ago" or "agosto" => 8,
        "sep" or "septiembre" => 9, "oct" or "octubre" => 10, "nov" or "noviembre" => 11, "dic" or "diciembre" => 12,
        _ => 0
    };
}
