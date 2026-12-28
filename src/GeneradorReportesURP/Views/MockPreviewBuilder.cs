using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GeneradorReportesURP.Models;

namespace GeneradorReportesURP.Views;

public static class MockPreviewBuilder
{
    public static void PopulatePage(
        StackPanel panel,
        string pageKey,
        ReportOptions options,
        AppConfig config,
        out string pageNumber)
    {
        panel.Children.Clear();

        if (pageKey == "portada")
        {
            pageNumber = "1";
            panel.Children.Add(new TextBlock
            {
                Text = options.BuildTitle(),
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                TextDecorations = TextDecorations.Underline,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 6, 0, 4)
            });
            panel.Children.Add(new TextBlock
            {
                Text = config.InstitutionName,
                FontSize = 9.5,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 12)
            });
            panel.Children.Add(SectionBox("Estadística por tipo de uso según mes"));
            panel.Children.Add(PlaceholderBox("Tabla mensual (Sesiones, Búsquedas, Descargas, Total)", 100));
            panel.Children.Add(PlaceholderBox("Gráfico de barras apiladas a color (Tipo de Uso por Mes)", 150));
            return;
        }

        if (pageKey == "graficos")
        {
            pageNumber = "3";
            panel.Children.Add(SectionBox("Gráficos comparativos de uso por recurso"));
            panel.Children.Add(PlaceholderBox("Barras apiladas: Recurso por Mes (Top 11 + Otros)", 175));
            var start = SpanishMonths.GetName(options.StartMonth);
            var end = SpanishMonths.GetName(options.EndMonth);
            panel.Children.Add(PlaceholderBox($"Gráfico circular: Uso de Recursos ({start} a {end})", 175));
            return;
        }

        if (pageKey == "mapas")
        {
            pageNumber = "11";
            if (!options.IncludeHeatmaps)
            {
                panel.Children.Add(new TextBlock
                {
                    Text = "Esta página se omitirá porque 'Incluir mapas de calor' está desactivado.",
                    FontSize = 11,
                    Foreground = Brush("#616E7C"),
                    TextAlignment = TextAlignment.Center,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(10, 90, 10, 0)
                });
                return;
            }
            panel.Children.Add(SectionBox("Frecuencia de uso por horarios y fechas"));
            panel.Children.Add(PlaceholderBox("Mapa de calor: Hora del día × día de la semana", 160, "#F2F6FC"));
            panel.Children.Add(PlaceholderBox("Mapa de calor: Mes × fecha (recortado al periodo)", 140, "#F2F6FC"));
            return;
        }

        // Contacto
        pageNumber = options.IncludeHeatmaps ? "12" : "11";
        panel.Children.Add(Line("Contacto:", bold: true, marginTop: 14));
        panel.Children.Add(Line($"{config.DefaultHeadRole}:", bold: true, underline: true, marginTop: 12));
        panel.Children.Add(Line(config.DefaultHeadName));
        if (!string.IsNullOrWhiteSpace(config.DefaultHeadEmail))
            panel.Children.Add(Line(config.DefaultHeadEmail, colorHex: "#0563C1", underline: true));

        if (options.HasCustomAuthor)
        {
            var heading = string.IsNullOrWhiteSpace(options.AuthorRole)
                ? "Autor del reporte:"
                : "Personal de Soporte e Informática:";
            panel.Children.Add(Line(heading, bold: true, underline: true, marginTop: 16));
            var lineText = string.IsNullOrWhiteSpace(options.AuthorRole)
                ? $"{options.AuthorName.Trim()} – autor del reporte"
                : $"{options.AuthorName.Trim()} ({options.AuthorRole.Trim()}) – autor del reporte";
            panel.Children.Add(Line(lineText));
            if (!string.IsNullOrWhiteSpace(options.AuthorEmail))
                panel.Children.Add(Line(options.AuthorEmail.Trim(), colorHex: "#0563C1", underline: true));
        }

        panel.Children.Add(Line(config.ContactLibraryName, bold: true, colorHex: "#6A8E4E", marginTop: 22));
        panel.Children.Add(Line(config.ContactPhone, bold: true, colorHex: "#7F7F7F"));
    }

    private static Border SectionBox(string text) => new()
    {
        BorderBrush = Brushes.Black,
        BorderThickness = new Thickness(1.6),
        Background = Brushes.White,
        Padding = new Thickness(8, 7, 8, 7),
        Margin = new Thickness(0, 6, 0, 10),
        Child = new TextBlock { Text = text, FontSize = 9.5, FontWeight = FontWeights.Bold, TextAlignment = TextAlignment.Center }
    };

    private static Border PlaceholderBox(string caption, double height, string bgHex = "#F8FAFC") => new()
    {
        BorderBrush = Brush("#D9E2EC"),
        BorderThickness = new Thickness(1),
        Background = Brush(bgHex),
        Height = height,
        Margin = new Thickness(0, 0, 0, 12),
        Child = new TextBlock
        {
            Text = caption,
            FontSize = 9.5,
            Foreground = Brush("#616E7C"),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(12)
        }
    };

    private static TextBlock Line(string text, bool bold = false, bool underline = false, string colorHex = "#111111", double marginTop = 3) => new()
    {
        Text = text,
        FontSize = 9.5,
        FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
        TextDecorations = underline ? TextDecorations.Underline : null,
        Foreground = Brush(colorHex),
        Margin = new Thickness(0, marginTop, 0, 0),
        TextWrapping = TextWrapping.Wrap
    };

    private static SolidColorBrush Brush(string hex) => (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
}
