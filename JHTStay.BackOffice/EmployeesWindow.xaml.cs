using System.Windows;
using System.Windows.Input;
using JHTStay.Data.Entities;
using JHTStay.Data.Services;
using Microsoft.EntityFrameworkCore;

namespace JHTStay.BackOffice;

public partial class EmployeesWindow : Window
{
    private const int PageSize = 10;
    private int _page = 1;

    public EmployeesWindow()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            using var context = App.CreateDbContext();
            var (items, total) = await new EmployeeService(context).GetPagedAsync(SearchBox.Text, _page, PageSize);

            int totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));

            if (_page > totalPages)
            {
                _page = totalPages;
                await LoadAsync();
                return;
            }

            EmployeesGrid.ItemsSource = items;
            PageText.Text = $"Page {_page} / {totalPages} ({total} résultat(s))";
            PrevButton.IsEnabled = _page > 1;
            NextButton.IsEnabled = _page < totalPages;
        }
        catch (Exception ex)
        {
            ShowError("Impossible de charger les employés.", ex);
        }
    }

    private async Task SaveAsync(EmployeeEditWindow editor)
    {
        var emp = editor.Result;
        try
        {
            using var context = App.CreateDbContext();
            var service = new EmployeeService(context);

            if (emp.Id == 0)
            {
                await service.CreateAsync(emp.FullName, emp.Email, editor.NewPassword ?? string.Empty, emp.Role);
            }
            else
            {
                await service.UpdateAsync(emp.Id, emp.FullName, emp.Email, emp.Role, emp.IsActive, editor.NewPassword);
            }

            await LoadAsync();
        }
        catch (DbUpdateException)
        {
            MessageBox.Show("Cet email est déjà utilisé par un autre employé.", "Enregistrement impossible",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (InvalidOperationException ex)
        {
            MessageBox.Show(ex.Message, "Enregistrement impossible",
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
        var editor = new EmployeeEditWindow(null) { Owner = this };
        if (editor.ShowDialog() == true)
        {
            await SaveAsync(editor);
        }
    }

    private async void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (EmployeesGrid.SelectedItem is not Employee selected)
        {
            MessageBox.Show("Sélectionnez un employé.", "Information",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var editor = new EmployeeEditWindow(selected) { Owner = this };
        if (editor.ShowDialog() == true)
        {
            await SaveAsync(editor);
        }
    }

    private void EmployeesGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        Edit_Click(sender, e);
    }

    private static void ShowError(string message, Exception ex)
    {
        MessageBox.Show($"{message}\n\n{ex.Message}", "Erreur",
            MessageBoxButton.OK, MessageBoxImage.Error);
    }
}
