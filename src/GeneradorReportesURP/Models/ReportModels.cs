namespace GeneradorReportesURP.Models;

public enum AccessCategory
{
    Suscripcion,
    AccesoAbierto,
    Libre
}

public static class AccessCategoryExtensions
{
    public static string ToDisplayName(this AccessCategory category) => category switch
    {
        AccessCategory.Suscripcion => "Suscripción",
        AccessCategory.AccesoAbierto => "Acceso Abierto",
        AccessCategory.Libre => "Libre",
        _ => "Acceso Abierto"
    };
}

public static class SpanishMonths
{
    private static readonly string[] Names =
    [
        "", "Enero", "Febrero", "Marzo", "Abril", "Mayo", "Junio",
        "Julio", "Agosto", "Septiembre", "Octubre", "Noviembre", "Diciembre"
    ];

    private static readonly string[] ShortNames =
    [
        "", "Ene", "Feb", "Mar", "Abr", "May", "Jun",
        "Jul", "Ago", "Sep", "Oct", "Nov", "Dic"
    ];

    public static string GetName(int month) =>
        month >= 1 && month <= 12 ? Names[month] : throw new ArgumentOutOfRangeException(nameof(month));

    public static string GetShortName(int month) =>
        month >= 1 && month <= 12 ? ShortNames[month] : throw new ArgumentOutOfRangeException(nameof(month));

    public static IReadOnlyList<int> GetRange(int startMonth, int endMonth)
    {
        if (startMonth < 1 || startMonth > 12 || endMonth < 1 || endMonth > 12 || startMonth > endMonth)
            throw new ArgumentException("El mes de inicio debe ser menor o igual al mes de fin (1–12).");

        var list = new List<int>();
        for (int m = startMonth; m <= endMonth; m++) list.Add(m);
        return list;
    }
}

public sealed record UsageMetrics(int Sesiones, int Busquedas, int Descargas)
{
    public int Total => Sesiones + Busquedas + Descargas;

    public static UsageMetrics Zero => new(0, 0, 0);

    public UsageMetrics Add(UsageMetrics other) =>
        new(Sesiones + other.Sesiones, Busquedas + other.Busquedas, Descargas + other.Descargas);
}

public sealed class ResourceRecord
{
    public string Name { get; init; } = string.Empty;
    public AccessCategory Access { get; set; } = AccessCategory.AccesoAbierto;
    public Dictionary<int, UsageMetrics> Monthly { get; } = [];

    public int TotalSesiones => Monthly.Values.Sum(v => v.Sesiones);
    public int TotalBusquedas => Monthly.Values.Sum(v => v.Busquedas);
    public int TotalDescargas => Monthly.Values.Sum(v => v.Descargas);
    public int Total => TotalSesiones + TotalBusquedas + TotalDescargas;
}

public sealed class HeatmapData
{
    public string[] DayLabels { get; init; } = ["Dom", "Sáb", "Vie", "Jue", "Mié", "Mar", "Lun"];
    public int[,] HourByDay { get; init; } = new int[7, 24];

    public int[] MonthNumbers { get; init; } = [];
    public int[,] MonthByDay { get; init; } = new int[0, 31];

    public bool HasHourData => HourByDay.Cast<int>().Any(v => v > 0);
    public bool HasMonthData => MonthNumbers.Length > 0 && MonthByDay.Cast<int>().Any(v => v > 0);
}

public sealed class ConsolidatedReportData
{
    public int Year { get; init; }
    public IReadOnlyList<int> Months { get; init; } = [];
    public IReadOnlyList<ResourceRecord> Resources { get; init; } = [];
    public HeatmapData? Heatmaps { get; set; }

    public UsageMetrics GetMonthTotals(int month)
    {
        int s = 0, b = 0, d = 0;
        foreach (var r in Resources)
        {
            if (r.Monthly.TryGetValue(month, out var m))
            {
                s += m.Sesiones;
                b += m.Busquedas;
                d += m.Descargas;
            }
        }
        return new UsageMetrics(s, b, d);
    }

    public UsageMetrics GrandTotals =>
        new(Resources.Sum(r => r.TotalSesiones), Resources.Sum(r => r.TotalBusquedas), Resources.Sum(r => r.TotalDescargas));

    public int GetAccessTotal(AccessCategory cat) =>
        Resources.Where(r => r.Access == cat).Sum(r => r.Total);
}

public sealed class ReportOptions
{
    public int Year { get; set; } = DateTime.Now.Year;
    public int StartMonth { get; set; } = 8;
    public int EndMonth { get; set; } = 12;
    public bool UseCustomAuthor { get; set; } = false;
    public string AuthorName { get; set; } = string.Empty;
    public string AuthorRole { get; set; } = string.Empty;
    public string AuthorEmail { get; set; } = string.Empty;
    public string AuthorCode { get; set; } = string.Empty;
    public string OutputFolder { get; set; } = string.Empty;
    public bool IncludeHeatmaps { get; set; } = true;
    public bool ShowBrowser { get; set; } = false;

    public bool HasCustomAuthor => UseCustomAuthor && !string.IsNullOrWhiteSpace(AuthorName);

    public string BuildTitle()
    {
        var start = SpanishMonths.GetName(StartMonth).ToUpperInvariant();
        var end = SpanishMonths.GetName(EndMonth).ToUpperInvariant();
        return StartMonth == EndMonth
            ? $"REPORTE DE USO DE BASES DE DATOS – {start} {Year}"
            : $"REPORTE DE USO DE BASES DE DATOS – {start} A {end} {Year}";
    }

    public string BuildFileName()
    {
        var start = SpanishMonths.GetName(StartMonth).ToUpperInvariant();
        var end = SpanishMonths.GetName(EndMonth).ToUpperInvariant();
        return StartMonth == EndMonth
            ? $"REPORTE DE USO DE BASES DE DATOS - {start} {Year}.pdf"
            : $"REPORTE DE USO DE BASES DE DATOS - {start} A {end} {Year}.pdf";
    }

    public string BuildFooterAuthorLine(AppConfig config)
    {
        if (!HasCustomAuthor)
        {
            var head = config.DefaultHeadName.Trim().ToUpperInvariant();
            var role = config.DefaultHeadRole.Trim().ToUpperInvariant();
            return string.IsNullOrEmpty(role)
                ? $"AUTOR DEL REPORTE: {head}"
                : $"AUTOR DEL REPORTE: {head} – {role}";
        }

        var author = AuthorName.Trim().ToUpperInvariant();
        var code = AuthorCode.Trim().ToUpperInvariant();
        var customRole = AuthorRole.Trim().ToUpperInvariant();
        var nameWithCode = string.IsNullOrEmpty(code) ? author : $"{author} {code}";

        return string.IsNullOrEmpty(customRole)
            ? $"AUTOR DEL REPORTE: {nameWithCode}"
            : $"AUTOR DEL REPORTE: {nameWithCode} – {customRole}";
    }
}

public sealed record ProgressUpdate(int Percentage, string Stage, string? LogLine = null);

public sealed record ManualCsvEntry(int Month, string FilePath)
{
    public string MonthName => SpanishMonths.GetName(Month);
    public string FileName => Path.GetFileName(FilePath);
}
