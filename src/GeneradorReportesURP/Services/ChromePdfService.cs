using System.Net;
using GeneradorReportesURP.Models;
using Microsoft.Playwright;

namespace GeneradorReportesURP.Services;

public sealed class ChromePdfService
{
    public static string? FindGoogleChromePath()
    {
        string[] candidates =
        [
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Google", "Chrome", "Application", "chrome.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Google", "Chrome", "Application", "chrome.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Google", "Chrome", "Application", "chrome.exe")
        ];

        return candidates.FirstOrDefault(File.Exists);
    }

    public static void EnsureChromeInstalled()
    {
        if (FindGoogleChromePath() is null)
        {
            throw new InvalidOperationException(
                "No se detectó Google Chrome en esta PC. Instale Google Chrome para generar reportes y extraer datos desde Elogim.");
        }
    }

    public async Task ExportInstitutionalPdfAsync(
        string htmlContent,
        string outputPdfPath,
        AppConfig config,
        string footerAuthorLine,
        string? logoFullPath,
        CancellationToken cancellationToken = default)
    {
        EnsureChromeInstalled();

        var dir = Path.GetDirectoryName(outputPdfPath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        var logoImgTag = BuildLogoDataImgTag(logoFullPath);
        var headerTitle = WebUtility.HtmlEncode(config.HeaderLibraryTitle);
        var footerAuthor = WebUtility.HtmlEncode(footerAuthorLine);

        var headerTemplate =
            $"<div style=\"width:100%;padding:0 18mm;display:flex;align-items:center;justify-content:space-between;font-family:'Segoe UI',Arial,sans-serif;\">" +
            $"<span style=\"font-size:8.5pt;color:#7F7F7F;letter-spacing:0.2px;\">{headerTitle}</span>" +
            $"{logoImgTag}</div>";

        var footerTemplate =
            $"<div style=\"width:100%;padding:0 18mm;font-family:'Segoe UI',Arial,sans-serif;-webkit-print-color-adjust:exact;print-color-adjust:exact;\">" +
            $"<div style=\"border-top:5px solid #00B050;width:100%;margin-bottom:5px;\"></div>" +
            $"<div style=\"display:flex;align-items:center;justify-content:space-between;font-size:7.5pt;color:#7F7F7F;\">" +
            $"<span>{footerAuthor}</span>" +
            $"<span class=\"pageNumber\"></span>" +
            $"</div></div>";

        cancellationToken.ThrowIfCancellationRequested();

        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Channel = "chrome",
            Headless = true
        });

        await using var context = await browser.NewContextAsync();
        var page = await context.NewPageAsync();
        await page.SetContentAsync(htmlContent, new PageSetContentOptions { WaitUntil = WaitUntilState.Load });

        cancellationToken.ThrowIfCancellationRequested();

        await page.PdfAsync(new PagePdfOptions
        {
            Path = outputPdfPath,
            Format = "A4",
            PrintBackground = true,
            DisplayHeaderFooter = true,
            HeaderTemplate = headerTemplate,
            FooterTemplate = footerTemplate,
            Margin = new Margin
            {
                Top = "23mm",
                Bottom = "23mm",
                Left = "18mm",
                Right = "18mm"
            }
        });
    }

    private static string BuildLogoDataImgTag(string? logoFullPath)
    {
        if (string.IsNullOrWhiteSpace(logoFullPath) || !File.Exists(logoFullPath))
            return string.Empty;

        var ext = Path.GetExtension(logoFullPath).ToLowerInvariant();
        var mime = ext == ".jpg" || ext == ".jpeg" ? "image/jpeg" : "image/png";
        var b64 = Convert.ToBase64String(File.ReadAllBytes(logoFullPath));
        return $"<img src=\"data:{mime};base64,{b64}\" style=\"height:28px;width:auto;object-fit:contain;\" />";
    }
}
