using System.IO;
using JHTStay.Data.Services;
using JHTStay.Data.Services;
using System.IO;
using JHTStay.Data.Services;
using System.Windows;
using System.Windows.Input;
using JHTStay.Data.Entities;
using JHTStay.Data.Services;

namespace JHTStay.BackOffice;

public partial class CustomersWindow : Window
{
    private const int PageSize = 10;
    private int _page = 1;

    public CustomersWindow()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            using var context = App.CreateDbContext();
            var (items, total) = await new CustomerService(context).GetPagedAsync(SearchBox.Text, _page, PageSize);

            int totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));

            if (_page > totalPages)
            {
                _page = totalPages;
                await LoadAsync();
                return;
            }

            CustomersGrid.ItemsSource = items;
            PageText.Text = $"Page {_page} / {totalPages} ({total} résultat(s))";
            PrevButton.IsEnabled = _page > 1;
            NextButton.IsEnabled = _page < totalPages;
        }
        catch (Exception ex)
        {
            ShowError("Impossible de charger les clients.", ex);
        }
    }

    private async Task SaveAsync(Customer customer)
    {
        try
        {
            using var context = App.CreateDbContext();
            await new CustomerService(context).SaveAsync(customer);
            await LoadAsync();
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException)
        {
            MessageBox.Show("Cet email est déjà utilisé par un autre client.", "Enregistrement impossible",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception ex)
        {
            ShowError("Enregistrement impossible.", ex);
        }
    }

    private async void Search_Click(object sender, RoutedEventArgs e)
    {
        _page = 1;
        await LoadAsync();
    }

    private async void SearchBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            _page = 1;
            await LoadAsync();
        }
    }

    private async void Prev_Click(object sender, RoutedEventArgs e)
    {
        _page--;
        await LoadAsync();
    }

    private async void Next_Click(object sender, RoutedEventArgs e)
    {
        _page++;
        await LoadAsync();
    }

    private async void New_Click(object sender, RoutedEventArgs e)
    {
        var editor = new CustomerEditWindow(null) { Owner = this };
        if (editor.ShowDialog() == true)
        {
            await SaveAsync(editor.Result);
        }
    }

    private async void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (CustomersGrid.SelectedItem is not Customer selected)
        {
            MessageBox.Show("Sélectionnez un client.", "Information",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var editor = new CustomerEditWindow(selected) { Owner = this };
        if (editor.ShowDialog() == true)
        {
            await SaveAsync(editor.Result);
        }
    }

    private void CustomersGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        Edit_Click(sender, e);
    }

    private async void Delete_Click(object sender, RoutedEventArgs e)
    {

        if (!App.IsAdmin)
        {
            MessageBox.Show("Seul un administrateur peut effectuer cette action.", "Accès refusé",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (CustomersGrid.SelectedItem is not Customer selected)
        {
            MessageBox.Show("Sélectionnez un client.", "Information",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var confirm = MessageBox.Show(
            $"Supprimer le client {selected.FirstName} {selected.LastName} ?",
            "Confirmation",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (confirm != MessageBoxResult.Yes) return;

        try
        {
            using var context = App.CreateDbContext();
            await new CustomerService(context).DeleteAsync(selected.Id);
            await LoadAsync();
        }
        catch (InvalidOperationException ex)
        {
            MessageBox.Show(ex.Message, "Suppression impossible",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception ex)
        {
            ShowError("Suppression impossible.", ex);
        }
    }

    private static void ShowError(string message, Exception ex)
    {
        MessageBox.Show($"{message}\n\n{ex.Message}", "Erreur",
            MessageBoxButton.OK, MessageBoxImage.Error);
    }

    private async void ExportCsv_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Filter = "Fichier CSV (*.csv)|*.csv",
            FileName = $"clients_{DateTime.Now:yyyyMMdd}.csv"
        };

        if (dialog.ShowDialog() != true) return;

        try
        {
            using var context = App.CreateDbContext();
            string csv = await new CsvExportService(context).ExportCustomersAsync();

            // UTF-8 avec BOM : les accents s'affichent correctement dans Excel
            await File.WriteAllTextAsync(dialog.FileName, csv, new System.Text.UTF8Encoding(true));

            MessageBox.Show("Export terminé.", "Export CSV", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            ShowError("Export impossible.", ex);
        }
    }

    private async void ImportCsv_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "Fichier CSV (*.csv)|*.csv"
        };

        if (dialog.ShowDialog() != true) return;

        try
        {
            string csv = await File.ReadAllTextAsync(dialog.FileName);

            using var context = App.CreateDbContext();
            var (added, skipped, errors) = await new CsvImportService(context).ImportCustomersAsync(csv);

            string message = $"Clients ajoutés : {added}\nDéjà existants (ignorés) : {skipped}";
            if (errors.Count > 0)
            {
                message += $"\n\nLignes en erreur ({errors.Count}) :\n" + string.Join("\n", errors.Take(10));
            }

            MessageBox.Show(message, "Import CSV", MessageBoxButton.OK, MessageBoxImage.Information);
            await LoadAsync();
        }
        catch (Exception ex)
        {
            ShowError("Import impossible.", ex);
        }
    }

    private async void ExportExcel_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Filter = "Classeur Excel (*.xlsx)|*.xlsx",
            FileName = $"clients_{DateTime.Now:yyyyMMdd}.xlsx"
        };

        if (dialog.ShowDialog() != true) return;

        try
        {
            using var context = App.CreateDbContext();
            byte[] content = await new ExcelExportService(context).ExportCustomersAsync();
            await File.WriteAllBytesAsync(dialog.FileName, content);

            MessageBox.Show("Export Excel terminé.", "Export", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            ShowError("Export Excel impossible.", ex);
        }
    }
}
