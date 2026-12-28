using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using GeneradorReportesURP.Models;
using Microsoft.Win32;

namespace GeneradorReportesURP.Views;

public partial class ManualCsvPanel : UserControl
{
    public ObservableCollection<ManualCsvEntry> Entries { get; } = [];
    public event EventHandler? ChooseFolderRequested;

    public string? SuscripcionPath { get; private set; }
    public string? AccesoAbiertoPath { get; private set; }
    public string? LibrePath { get; private set; }

    public int SelectedYear => CmbYear.SelectedItem is int y ? y : DateTime.Now.Year;

    public string OutputFolder
    {
        get => TxtFolder.Text;
        set => TxtFolder.Text = value;
    }

    public ManualCsvPanel()
    {
        InitializeComponent();
        GridCsvs.ItemsSource = Entries;

        int currentYear = DateTime.Now.Year;
        for (int y = currentYear + 1; y >= currentYear - 4; y--)
            CmbYear.Items.Add(y);
        CmbYear.SelectedItem = currentYear;

        for (int m = 1; m <= 12; m++)
            CmbNextMonth.Items.Add(SpanishMonths.GetName(m));
        CmbNextMonth.SelectedIndex = 7; // Agosto
    }

    public Dictionary<int, string> BuildMonthlyDictionary() =>
        Entries.OrderBy(e => e.Month).ToDictionary(e => e.Month, e => e.FilePath);

    private void BtnAdd_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Seleccionar archivo CSV mensual",
            Filter = "Archivos CSV (*.csv)|*.csv"
        };
        if (dialog.ShowDialog() != true) return;

        int month = CmbNextMonth.SelectedIndex + 1;
        var existing = Entries.FirstOrDefault(x => x.Month == month);
        if (existing is not null) Entries.Remove(existing);

        Entries.Add(new ManualCsvEntry(month, dialog.FileName));
        if (CmbNextMonth.SelectedIndex < 11)
            CmbNextMonth.SelectedIndex++;
    }

    private void BtnRemove_Click(object sender, RoutedEventArgs e)
    {
        if (GridCsvs.SelectedItem is ManualCsvEntry item)
            Entries.Remove(item);
    }

    private void BtnClear_Click(object sender, RoutedEventArgs e)
    {
        Entries.Clear();
    }

    private void BtnPickAccess_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Seleccionar CSV de tipo de acceso",
            Filter = "Archivos CSV (*.csv)|*.csv"
        };
        if (dialog.ShowDialog() != true) return;

        var tag = (sender as Button)?.Tag as string;
        if (tag == "sus") { SuscripcionPath = dialog.FileName; TxtSus.Text = Path.GetFileName(dialog.FileName); }
        else if (tag == "open") { AccesoAbiertoPath = dialog.FileName; TxtAbierto.Text = Path.GetFileName(dialog.FileName); }
        else if (tag == "free") { LibrePath = dialog.FileName; TxtLibre.Text = Path.GetFileName(dialog.FileName); }
    }

    private void BtnChooseFolder_Click(object sender, RoutedEventArgs e) =>
        ChooseFolderRequested?.Invoke(this, EventArgs.Empty);
}
