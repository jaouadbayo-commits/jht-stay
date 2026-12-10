using System.Globalization;
using System.Windows;
using JHTStay.Data;
using JHTStay.Data.Services;

namespace JHTStay.BackOffice;

public partial class DashboardWindow : Window
{
    public DashboardWindow()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            using var context = App.CreateDbContext();
            var service = new DashboardService(context);

            ActiveText.Text = (await service.GetActiveReservationsTodayAsync()).ToString();

            decimal revenue = await service.GetRevenueThisMonthAsync();
            RevenueText.Text = revenue.ToString("N2", CultureInfo.CurrentCulture) + " €";

            var (occupied, active, rate) = await service.GetOccupancyTodayAsync();
            OccupancyText.Text = $"{rate:P0}  ({occupied} / {active} chambres)";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Impossible de charger le tableau de bord.\n\n{ex.Message}", "Erreur",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e)
    {
        await LoadAsync();
    }
}
