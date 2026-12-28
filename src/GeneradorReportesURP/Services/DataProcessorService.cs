using System.Globalization;
using System.Text;
using GeneradorReportesURP.Models;

namespace GeneradorReportesURP.Services;

public sealed class DataProcessorService
{
    private static readonly Dictionary<string, AccessCategory> FallbackAccessCatalog = new(StringComparer.OrdinalIgnoreCase)
    {
        ["5 Minute Consult"] = AccessCategory.Suscripcion,
        ["Access medicina - Espanol"] = AccessCategory.Suscripcion,
        ["ASN NEURO"] = AccessCategory.Suscripcion,
        ["BioDigital"] = AccessCategory.Suscripcion,
        ["BMJ Best Practice"] = AccessCategory.Suscripcion,
        ["Clinical Key"] = AccessCategory.Suscripcion,
        ["Clinical Key Student"] = AccessCategory.Suscripcion,
        ["DynaMedex"] = AccessCategory.Suscripcion,
        ["Ebooks de Ovid"] = AccessCategory.Suscripcion,
        ["Embase"] = AccessCategory.Suscripcion,
        ["Health Library"] = AccessCategory.Suscripcion,
        ["New England Journal of Medicine"] = AccessCategory.Suscripcion,
        ["ScienceDirect"] = AccessCategory.Suscripcion,
        ["Scopus"] = AccessCategory.Suscripcion,
        ["Springer Link"] = AccessCategory.Suscripcion,
        ["Bvsalud"] = AccessCategory.Libre,
        ["Redalyc"] = AccessCategory.Libre,
        ["SpringerOpen"] = AccessCategory.Libre
    };

    public ConsolidatedReportData BuildConsolidated(
        int year,
        IReadOnlyDictionary<int, string> monthlyCsvPaths,
        string? suscripcionCsvPath = null,
        string? accesoAbiertoCsvPath = null,
        string? libreCsvPath = null,
        HeatmapData? heatmaps = null)
    {
        if (monthlyCsvPaths.Count == 0)
            throw new InvalidOperationException("Debe proporcionar al menos un archivo CSV mensual.");

        var orderedMonths = monthlyCsvPaths.Keys.OrderBy(m => m).ToList();
        var accessMap = BuildAccessMap(suscripcionCsvPath, accesoAbiertoCsvPath, libreCsvPath);
        var byResource = new Dictionary<string, ResourceRecord>(StringComparer.OrdinalIgnoreCase);

        foreach (var month in orderedMonths)
        {
            var path = monthlyCsvPaths[month];
            var rows = ParseResourceCsv(path);

            foreach (var row in rows)
            {
                if (!byResource.TryGetValue(row.ResourceName, out var record))
                {
                    record = new ResourceRecord
                    {
                        Name = row.ResourceName,
                        Access = ResolveAccess(row.ResourceName, accessMap)
                    };
                    foreach (var m in orderedMonths)
                    {
                        record.Monthly[m] = UsageMetrics.Zero;
                    }
                    byResource[row.ResourceName] = record;
                }

                // Accumulate duplicate entries (e.g., duplicate resource rows exported by Elogim).
                var existing = record.Monthly.GetValueOrDefault(month, UsageMetrics.Zero);
                record.Monthly[month] = existing.Add(row.Metrics);
            }
        }

        var sortedResources = byResource.Values
            .OrderBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new ConsolidatedReportData
        {
            Year = year,
            Months = orderedMonths,
            Resources = sortedResources,
            Heatmaps = heatmaps
        };
    }

    public IReadOnlyList<CsvResourceRow> ParseResourceCsv(string filePath)
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException($"No se encontró el archivo CSV: {filePath}", filePath);

        var lines = ReadAllLinesWithFallbackEncoding(filePath);
        if (lines.Count < 2)
            return [];

        char delimiter = DetectDelimiter(lines[0]);
        var header = ParseCsvLine(lines[0], delimiter);
        int colRes = FindColumn(header, "recurso", "recursos");
        int colSes = FindColumn(header, "sesiones");
        int colBus = FindColumn(header, "búsquedas", "busquedas");
        int colDes = FindColumn(header, "descargas");
        int colTot = FindColumn(header, "total");

        if (colRes < 0 || colSes < 0 || colBus < 0 || colDes < 0)
            throw new InvalidDataException($"El archivo '{Path.GetFileName(filePath)}' no contiene las columnas esperadas (Recursos, Sesiones, Búsquedas, Descargas).");

        var results = new List<CsvResourceRow>();
        for (int i = 1; i < lines.Count; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;

            var cols = ParseCsvLine(lines[i], delimiter);
            if (cols.Count <= Math.Max(colRes, Math.Max(colSes, Math.Max(colBus, colDes))))
                continue;

            var name = cols[colRes].Trim();
            if (string.IsNullOrWhiteSpace(name) || name.Equals("Total", StringComparison.OrdinalIgnoreCase))
                continue;

            int ses = ParseCleanInt(cols[colSes]);
            int bus = ParseCleanInt(cols[colBus]);
            int des = ParseCleanInt(cols[colDes]);
            var metrics = new UsageMetrics(ses, bus, des);

            if (colTot >= 0 && colTot < cols.Count)
            {
                int declared = ParseCleanInt(cols[colTot]);
                if (declared != metrics.Total && declared > 0)
                {
                    throw new InvalidDataException(
                        $"Inconsistencia en '{Path.GetFileName(filePath)}' para '{name}': {ses}+{bus}+{des} != {declared}.");
                }
            }

            results.Add(new CsvResourceRow(name, metrics));
        }

        return results;
    }

    private Dictionary<string, AccessCategory> BuildAccessMap(
        string? suscripcionPath,
        string? accesoAbiertoPath,
        string? librePath)
    {
        var map = new Dictionary<string, AccessCategory>(StringComparer.OrdinalIgnoreCase);

        LoadAccessFile(accesoAbiertoPath, AccessCategory.AccesoAbierto, map);
        LoadAccessFile(librePath, AccessCategory.Libre, map);
        LoadAccessFile(suscripcionPath, AccessCategory.Suscripcion, map);

        return map;
    }

    private void LoadAccessFile(string? path, AccessCategory category, Dictionary<string, AccessCategory> map)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            return;

        foreach (var row in ParseResourceCsv(path))
        {
            map[row.ResourceName] = category;
        }
    }

    private static AccessCategory ResolveAccess(string resourceName, Dictionary<string, AccessCategory> dynamicMap)
    {
        if (dynamicMap.TryGetValue(resourceName, out var cat))
            return cat;

        if (FallbackAccessCatalog.TryGetValue(resourceName, out var fallback))
            return fallback;

        return AccessCategory.AccesoAbierto;
    }

    private static int FindColumn(IReadOnlyList<string> header, params string[] candidates)
    {
        for (int i = 0; i < header.Count; i++)
        {
            var normalized = header[i].Trim().TrimStart('\uFEFF').ToLowerInvariant();
            if (candidates.Any(c => normalized == c || normalized.Contains(c)))
                return i;
        }
        return -1;
    }

    private static int ParseCleanInt(string raw)
    {
        var cleaned = raw.Trim().Replace(",", string.Empty).Replace(".", string.Empty).Replace(" ", string.Empty);
        if (string.IsNullOrEmpty(cleaned)) return 0;
        return int.TryParse(cleaned, NumberStyles.Integer, CultureInfo.InvariantCulture, out var val) ? val : 0;
    }

    private static List<string> ReadAllLinesWithFallbackEncoding(string path)
    {
        var bytes = File.ReadAllBytes(path);
        var utf8Strict = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
        string content;
        try
        {
            content = utf8Strict.GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            content = Encoding.Latin1.GetString(bytes);
        }

        return content.Split(["\r\n", "\n", "\r"], StringSplitOptions.None).ToList();
    }

    private static char DetectDelimiter(string headerLine)
    {
        int commas = headerLine.Count(c => c == ',');
        int semicolons = headerLine.Count(c => c == ';');
        return semicolons > commas ? ';' : ',';
    }

    public static List<string> ParseCsvLine(string line, char delimiter = ',')
    {
        var result = new List<string>();
        var current = new StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (c == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    current.Append('"');
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (c == delimiter && !inQuotes)
            {
                result.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }

        result.Add(current.ToString());
        return result;
    }

    public sealed record CsvResourceRow(string ResourceName, UsageMetrics Metrics);
}
