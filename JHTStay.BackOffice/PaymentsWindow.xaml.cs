using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Windows;
using JHTStay.Data;
using JHTStay.Data.Entities;
using JHTStay.Data.Services;

namespace JHTStay.BackOffice;

public partial class PaymentsWindow : Window
{
    private readonly int _reservationId;
    private readonly string _label;

    public PaymentsWindow(Reservation reservation)
    {
        InitializeComponent();

        _reservationId = reservation.Id;
        _label = $"Réservation n° {reservation.Id} - {reservation.Customer.LastName} {reservation.Customer.FirstName}";
        Title = "Paiements - " + _label;

        MethodCombo.ItemsSource = Enum.GetValues<PaymentMethod>();
        MethodCombo.SelectedItem = PaymentMethod.Cash;

        Loaded += async (_, _) => await RefreshAsync();
    }

    private async Task RefreshAsync()
    {
        try
        {
            using var context = App.CreateDbContext();
            var service = new PaymentService(context);

            var reservation = await context.Reservations
                .AsNoTracking()
                .FirstAsync(r => r.Id == _reservationId);

            decimal paid = await service.GetPaidAmountAsync(_reservationId);
            decimal balance = reservation.TotalPrice - paid;

            SummaryText.Text =
                $"{_label}\n" +
                $"Total : {reservation.TotalPrice:N2} €   |   Payé : {paid:N2} €   |   Reste : {balance:N2} €";

            PaymentsGrid.ItemsSource = await service.GetPaymentsAsync(_reservationId);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Impossible de charger les paiements.\n\n{ex.Message}", "Erreur",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void Pay_Click(object sender, RoutedEventArgs e)
    {
        if (!decimal.TryParse(AmountBox.Text.Replace(',', '.'),
                NumberStyles.Number, CultureInfo.InvariantCulture, out decimal amount))
        {
            MessageBox.Show("Saisissez un montant valide.", "Validation",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (MethodCombo.SelectedItem is not PaymentMethod method)
        {
            MessageBox.Show("Choisissez un mode de paiement.", "Validation",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            using var context = App.CreateDbContext();
            await new PaymentService(context).AddPaymentAsync(_reservationId, amount, method);

            AmountBox.Clear();
            await RefreshAsync();
        }
        catch (InvalidOperationException ex)
        {
            MessageBox.Show(ex.Message, "Paiement refusé",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Encaissement impossible.\n\n{ex.Message}", "Erreur",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
