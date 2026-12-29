using GeneradorReportesURP.Models;
using GeneradorReportesURP.Services;
using Xunit;

namespace GeneradorReportesURP.Tests;

public sealed class CorePipelineTests
{
    [Fact]
    public void DataProcessor_ParsesQuotedThousands_AndSumsDuplicateResources()
    {
        var tmp = Path.Combine(Path.GetTempPath(), "urp_test_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tmp);
        try
        {
            var novCsv = Path.Combine(tmp, "noviembre.csv");
            File.WriteAllText(novCsv,
                "Recursos,Sesiones,Búsquedas,Descargas,Total\n" +
                "\"Clinical Key\",397,751,226,\"1,374\"\n" +
                "Redalyc,2,0,0,2\n" +
                "Redalyc,1,0,0,1\n");

            var processor = new DataProcessorService();
            var data = processor.BuildConsolidated(2026, new Dictionary<int, string> { [11] = novCsv });

            Assert.Equal(2, data.Resources.Count);
            var ck = Assert.Single(data.Resources, r => r.Name == "Clinical Key");
            Assert.Equal(1374, ck.Total);
            Assert.Equal(AccessCategory.Suscripcion, ck.Access);

            var red = Assert.Single(data.Resources, r => r.Name == "Redalyc");
            Assert.Equal(3, red.Total);
            Assert.Equal(AccessCategory.Libre, red.Access);
            Assert.Equal(1377, data.GrandTotals.Total);
        }
        finally
        {
            Directory.Delete(tmp, recursive: true);
        }
    }

    [Fact]
    public void DataProcessor_ThrowsOnInconsistentRowTotal()
    {
        var tmp = Path.Combine(Path.GetTempPath(), "urp_test_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tmp);
        try
        {
            var badCsv = Path.Combine(tmp, "bad.csv");
            File.WriteAllText(badCsv, "Recursos,Sesiones,Búsquedas,Descargas,Total\nScopus,10,5,2,999\n");

            var processor = new DataProcessorService();
            Assert.Throws<InvalidDataException>(() => processor.ParseResourceCsv(badCsv));
        }
        finally
        {
            Directory.Delete(tmp, recursive: true);
        }
    }

    [Fact]
    public void ReportHtml_EmptyAuthor_UsesDefaultHeadAndOmitsSupportSection()
    {
        var config = new AppConfig
        {
            InstitutionName = "Universidad Ejemplo",
            DefaultHeadName = "Lic. María Pérez Gómez",
            DefaultHeadRole = "Jefa de Biblioteca",
            DefaultHeadEmail = "jefa@ejemplo.edu"
        };
        var opts = new ReportOptions { Year = 2026, StartMonth = 8, EndMonth = 12, AuthorName = "" };
        var data = BuildSampleData();

        var footer = opts.BuildFooterAuthorLine(config);
        Assert.Equal("AUTOR DEL REPORTE: LIC. MARÍA PÉREZ GÓMEZ – JEFA DE BIBLIOTECA", footer);

        var html = new ReportHtmlBuilder().BuildHtml(data, opts, config);
        Assert.Contains(System.Net.WebUtility.HtmlEncode("Lic. María Pérez Gómez"), html);
        Assert.DoesNotContain("Personal de Soporte e Informática", html);
        Assert.DoesNotContain("Autor del reporte:", html);
    }

    [Fact]
    public void ReportHtml_CustomAuthor_EscapesHtmlInjectionSafely()
    {
        var config = new AppConfig { InstitutionName = "Uni <script>alert(1)</script>" };
        var opts = new ReportOptions
        {
            Year = 2026,
            StartMonth = 8,
            EndMonth = 12,
            UseCustomAuthor = true,
            AuthorName = "Ana <img src=x onerror=alert(1)>",
            AuthorRole = "Soporte e Informática",
            AuthorEmail = "ana@ejemplo.edu",
            AuthorCode = "202299999"
        };

        var footer = opts.BuildFooterAuthorLine(config);
        Assert.Contains("202299999", footer);
        Assert.Contains("SOPORTE E INFORMÁTICA", footer);

        var html = new ReportHtmlBuilder().BuildHtml(BuildSampleData(), opts, config);
        Assert.DoesNotContain("<script>", html);
        Assert.DoesNotContain("<img src=x", html);
        Assert.Contains("&lt;script&gt;", html);
        Assert.Contains(System.Net.WebUtility.HtmlEncode("Soporte e Informática"), html);
    }

    [Fact]
    public void AppConfig_ClonePreservesUiFontScale()
    {
        var cfg = new AppConfig { UiFontScale = 1.30 };
        var copy = cfg.Clone();
        Assert.Equal(1.30, copy.UiFontScale);
    }

    [Fact]
    public void DataProcessor_SupportsSemicolonDelimiterFromSpanishExcel()
    {
        var tmp = Path.Combine(Path.GetTempPath(), "urp_semi_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tmp);
        try
        {
            var csv = Path.Combine(tmp, "ago.csv");
            File.WriteAllText(csv, "Recursos;Sesiones;Búsquedas;Descargas;Total\nScopus;10;20;5;35\n");
            var rows = new DataProcessorService().ParseResourceCsv(csv);
            var row = Assert.Single(rows);
            Assert.Equal("Scopus", row.ResourceName);
            Assert.Equal(35, row.Metrics.Total);
        }
        finally
        {
            Directory.Delete(tmp, recursive: true);
        }
    }

    [Fact]
    public void ConfigService_DpapiRoundTrip_AndCorruptCipherFallback()
    {
        var protectedStr = ConfigService.ProtectSecret("Secreto!2026");
        Assert.NotEqual("Secreto!2026", protectedStr);
        Assert.Equal("Secreto!2026", ConfigService.UnprotectSecret(protectedStr));

        // Corrupt or foreign-machine base64 must return empty without throwing
        Assert.Equal(string.Empty, ConfigService.UnprotectSecret("bm90LWEtdmFsaWQtZHBhcGktYmxvYg=="));
    }

    [Fact]
    public void HeatmapExtractor_ParsesApexChartsJson_AndSlicesMonths()
    {
        var sampleJson = """
        [
          {
            "series": [
              {"name": "Lun", "data": [{"x": "0", "y": 55}, {"x": "1", "y": 40}]},
              {"name": "Mar", "data": [{"x": "0", "y": 11}]},
              {"name": "Mié", "data": [{"x": "0", "y": 75}]},
              {"name": "Jue", "data": [{"x": "0", "y": 45}]},
              {"name": "Vie", "data": [{"x": "0", "y": 38}]},
              {"name": "Sáb", "data": [{"x": "0", "y": 28}]},
              {"name": "Dom", "data": [{"x": "0", "y": 22}]}
            ]
          },
          {
            "series": [
              {"name": "Ene", "data": [{"x": "1", "y": 2}]},
              {"name": "Ago", "data": [{"x": "1", "y": 0}, {"x": "2", "y": 3}]},
              {"name": "Dic", "data": [{"x": "1", "y": 13}]}
            ]
          }
        ]
        """;

        var hm = ElogimHeatmapExtractor.ParseApexHeatmapJson(sampleJson);
        Assert.NotNull(hm);
        Assert.True(hm!.HasHourData);
        Assert.True(hm.HasMonthData);
        Assert.Equal("Dom", hm.DayLabels[0]);
        Assert.Equal(22, hm.HourByDay[0, 0]);
        Assert.Equal(55, hm.HourByDay[6, 0]);

        var svg = new HeatmapSvgBuilder().BuildMonthByDaySvg(hm, [8, 12], 2026);
        Assert.Contains("Ago", svg);
        Assert.Contains("Dic", svg);
        Assert.DoesNotContain(">Ene<", svg);
    }

    [Fact]
    public async Task ChromePdfService_ExportsValidPdf_WhenChromeIsInstalled()
    {
        if (ChromePdfService.FindGoogleChromePath() is null) return;

        var tmpPdf = Path.Combine(Path.GetTempPath(), $"urp_pdf_{Guid.NewGuid():N}.pdf");
        try
        {
            var config = new AppConfig();
            var opts = new ReportOptions { Year = 2026, StartMonth = 8, EndMonth = 12, IncludeHeatmaps = false };
            var html = new ReportHtmlBuilder().BuildHtml(BuildSampleData(), opts, config);

            await new ChromePdfService().ExportInstitutionalPdfAsync(
                html, tmpPdf, config, opts.BuildFooterAuthorLine(config), logoFullPath: null);

            Assert.True(File.Exists(tmpPdf));
            var bytes = await File.ReadAllBytesAsync(tmpPdf);
            Assert.True(bytes.Length > 5000);
            Assert.Equal("%PDF-", System.Text.Encoding.ASCII.GetString(bytes, 0, 5));
        }
        finally
        {
            if (File.Exists(tmpPdf)) File.Delete(tmpPdf);
        }
    }

    [Fact]
    public void ErrorMessageFormatter_HidesTechnicalPlaywrightStackTraces()
    {
        var raw = new TimeoutException("Timeout 30000ms exceeded.\nCall log:\n- waiting for locator <div onclick='foo()'>");
        var friendly = ErrorMessageFormatter.ToFriendlyMessage(raw, isManualMode: false);

        Assert.DoesNotContain("Call log", friendly);
        Assert.DoesNotContain("<div", friendly);
        Assert.Contains("Respaldo manual (CSV)", friendly);
    }

    private static ConsolidatedReportData BuildSampleData()
    {
        var r1 = new ResourceRecord { Name = "Clinical Key", Access = AccessCategory.Suscripcion };
        r1.Monthly[8] = new UsageMetrics(44, 108, 20);
        r1.Monthly[12] = new UsageMetrics(27, 44, 26);

        var r2 = new ResourceRecord { Name = "PUBMED", Access = AccessCategory.AccesoAbierto };
        r2.Monthly[8] = new UsageMetrics(10, 0, 8);
        r2.Monthly[12] = new UsageMetrics(4, 0, 4);

        return new ConsolidatedReportData
        {
            Year = 2026,
            Months = [8, 12],
            Resources = [r1, r2]
        };
    }
}
