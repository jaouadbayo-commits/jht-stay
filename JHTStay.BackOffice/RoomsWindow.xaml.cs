using System.Windows;
using System.Windows.Input;
using JHTStay.Data.Entities;
using JHTStay.Data.Services;

namespace JHTStay.BackOffice;

public partial class RoomsWindow : Window
{
    private const int PageSize = 10;
    private int _page = 1;

    public RoomsWindow()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            using var context = App.CreateDbContext();
            var (items, total) = await new RoomService(context).GetPagedAsync(SearchBox.Text, _page, PageSize);

            int totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));

            if (_page > totalPages)
            {
                _page = totalPages;
                await LoadAsync();
                return;
            }

            RoomsGrid.ItemsSource = items;
            PageText.Text = $"Page {_page} / {totalPages} ({total} résultat(s))";
            PrevButton.IsEnabled = _page > 1;
            NextButton.IsEnabled = _page < totalPages;
        }
        catch (Exception ex)
        {
            ShowError("Impossible de charger les chambres.", ex);
        }
    }

    private static async Task<List<RoomType>> LoadRoomTypesAsync()
    {
        using var context = App.CreateDbContext();
        var (items, _) = await new RoomTypeService(context).GetPagedAsync(null, 1, 1000);
        return items;
    }

    private async Task SaveAsync(Room room)
    {
        try
        {
            using var context = App.CreateDbContext();
            await new RoomService(context).SaveAsync(room);
            await LoadAsync();
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException)
        {
            MessageBox.Show("Ce numéro de chambre existe déjà.", "Enregistrement impossible",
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
        var roomTypes = await LoadRoomTypesAsync();
        if (roomTypes.Count == 0)
        {
            MessageBox.Show("Créez d'abord un type de chambre.", "Information",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var editor = new RoomEditWindow(null, roomTypes) { Owner = this };
        if (editor.ShowDialog() == true)
        {
            await SaveAsync(editor.Result);
        }
    }

    private async void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (RoomsGrid.SelectedItem is not Room selected)
        {
            MessageBox.Show("Sélectionnez une chambre.", "Information",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var roomTypes = await LoadRoomTypesAsync();
        var editor = new RoomEditWindow(selected, roomTypes) { Owner = this };
        if (editor.ShowDialog() == true)
        {
            await SaveAsync(editor.Result);
        }
    }

    private void RoomsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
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
        if (RoomsGrid.SelectedItem is not Room selected)
        {
            MessageBox.Show("Sélectionnez une chambre.", "Information",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var confirm = MessageBox.Show(
            $"Supprimer la chambre {selected.Number} ?",
            "Confirmation",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (confirm != MessageBoxResult.Yes) return;

        try
        {
            using var context = App.CreateDbContext();
            await new RoomService(context).DeleteAsync(selected.Id);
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
}
