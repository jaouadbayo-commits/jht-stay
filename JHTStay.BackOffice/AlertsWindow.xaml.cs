using System.Windows;
using JHTStay.Data;
using JHTStay.Data.Services;

namespace JHTStay.BackOffice;

public partial class AlertsWindow : Window
{
    public AlertsWindow()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            using var context = App.CreateDbContext();
            var service = new AlertService(context);

            ArrivalsGrid.ItemsSource = await service.GetTomorrowArrivalsAsync();
            DeparturesGrid.ItemsSource = await service.GetTodayDeparturesAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Impossible de charger les alertes.\n\n{ex.Message}", "Erreur",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
