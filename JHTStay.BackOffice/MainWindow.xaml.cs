using System.Windows;
using System.Windows.Input;
using JHTStay.Data.Entities;
using JHTStay.Data.Services;

namespace JHTStay.BackOffice;

public partial class MainWindow : Window
{
    private const int PageSize = 10;
    private int _page = 1;
    private int _totalPages = 1;

    public MainWindow()
    {
        InitializeComponent();
        if (App.CurrentEmployee?.Role == EmployeeRole.Admin) EmployeesButton.Visibility = Visibility.Visible;
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            using var context = App.CreateDbContext();
            var service = new RoomTypeService(context);
            var (items, total) = await service.GetPagedAsync(SearchBox.Text, _page, PageSize);

            _totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));

            if (_page > _totalPages)
            {
                _page = _totalPages;
                await LoadAsync();
                return;
            }

            RoomTypesGrid.ItemsSource = items;
            PageText.Text = $"Page {_page} / {_totalPages} ({total} résultat(s))";
            PrevButton.IsEnabled = _page > 1;
            NextButton.IsEnabled = _page < _totalPages;
        }
        catch (Exception ex)
        {
            ShowError("Impossible de charger les types de chambres.", ex);
        }
    }

    private async Task SaveAsync(RoomType roomType)
    {
        try
        {
            using var context = App.CreateDbContext();
            await new RoomTypeService(context).SaveAsync(roomType);
            await LoadAsync();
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
        if (!App.IsAdmin)
        {
            MessageBox.Show("Seul un administrateur peut modifier les types de chambres et les tarifs.", "Accès refusé", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        var editor = new RoomTypeEditWindow(null) { Owner = this };
        if (editor.ShowDialog() == true)
        {
            await SaveAsync(editor.Result);
        }
    }

    private async void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (!App.IsAdmin)
        {
            MessageBox.Show("Seul un administrateur peut modifier les types de chambres et les tarifs.", "Accès refusé", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (RoomTypesGrid.SelectedItem is not RoomType selected)
        {
            MessageBox.Show("Sélectionnez un type de chambre.", "Information", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var editor = new RoomTypeEditWindow(selected) { Owner = this };
        if (editor.ShowDialog() == true)
        {
            await SaveAsync(editor.Result);
        }
    }

    private void RoomTypesGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        Edit_Click(sender, e);
    }

    private async void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (!App.IsAdmin)
        {
            MessageBox.Show("Seul un administrateur peut modifier les types de chambres et les tarifs.", "Accès refusé", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (RoomTypesGrid.SelectedItem is not RoomType selected)
        {
            MessageBox.Show("Sélectionnez un type de chambre.", "Information", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var confirm = MessageBox.Show(
            $"Supprimer le type « {selected.Name} » ?",
            "Confirmation",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (confirm != MessageBoxResult.Yes) return;

        try
        {
            using var context = App.CreateDbContext();
            await new RoomTypeService(context).DeleteAsync(selected.Id);
            await LoadAsync();
        }
        catch (InvalidOperationException ex)
        {
            MessageBox.Show(ex.Message, "Suppression impossible", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception ex)
        {
            ShowError("Suppression impossible.", ex);
        }
    }

    private static void ShowError(string message, Exception ex)
    {
        MessageBox.Show($"{message}\n\n{ex.Message}", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
    }

    private void Rooms_Click(object sender, RoutedEventArgs e)
    {
        new RoomsWindow { Owner = this }.Show();
    }

    private void Customers_Click(object sender, RoutedEventArgs e)
    {
        new CustomersWindow { Owner = this }.Show();
    }

    private void Reservations_Click(object sender, RoutedEventArgs e)
    {
        new ReservationsWindow { Owner = this }.Show();
    }

    private void Employees_Click(object sender, RoutedEventArgs e)
    {
        new EmployeesWindow { Owner = this }.Show();
    }

    private void Alerts_Click(object sender, RoutedEventArgs e)
    {
        new AlertsWindow { Owner = this }.Show();
    }

    private void Dashboard_Click(object sender, RoutedEventArgs e)
    {
        new DashboardWindow { Owner = this }.Show();
    }
}
