using JHTStay.Data.Services;
using System.IO;
using JHTStay.Data.Services;
using Microsoft.EntityFrameworkCore;
using System.IO;
using System.Windows;
using System.Windows.Input;
using JHTStay.Data.Entities;
using JHTStay.Data.Services;

namespace JHTStay.BackOffice;

public partial class ReservationsWindow : Window
{
    private const int PageSize = 10;
    private int _page = 1;

    public ReservationsWindow()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            using var context = App.CreateDbContext();
            var (items, total) = await new ReservationService(context).GetPagedAsync(SearchBox.Text, _page, PageSize);

            int totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));

            if (_page > totalPages)
            {
                _page = totalPages;
                await LoadAsync();
                return;
            }

            ReservationsGrid.ItemsSource = items;
            PageText.Text = $"Page {_page} / {totalPages} ({total} résultat(s))";
            PrevButton.IsEnabled = _page > 1;
            NextButton.IsEnabled = _page < totalPages;
        }
        catch (Exception ex)
        {
            ShowError("Impossible de charger les réservations.", ex);
        }
    }

    private static async Task<List<Customer>> LoadCustomersAsync()
    {
        using var context = App.CreateDbContext();
        var (items, _) = await new CustomerService(context).GetPagedAsync(null, 1, 1000);
        return items;
    }

    private static async Task<List<RoomType>> LoadRoomTypesAsync()
    {
        using var context = App.CreateDbContext();
        var (items, _) = await new RoomTypeService(context).GetPagedAsync(null, 1, 1000);
        return items;
    }

    private async Task SaveAsync(Reservation reservation)
    {
        try
        {
            using var context = App.CreateDbContext();
            bool isNew = reservation.Id == 0;
            await new ReservationService(context).SaveAsync(reservation);
            if (isNew) await SendConfirmationAsync(reservation.Id);
            await LoadAsync();
        }
        catch (InvalidOperationException ex)
        {
            // Messages métier : chambre occupée, dates incorrectes, etc.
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
        var customers = await LoadCustomersAsync();
        var roomTypes = await LoadRoomTypesAsync();

        if (customers.Count == 0 || roomTypes.Count == 0)
        {
            MessageBox.Show("Créez d'abord au moins un client et un type de chambre.", "Information",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var editor = new ReservationEditWindow(null, customers, roomTypes) { Owner = this };
        if (editor.ShowDialog() == true)
        {
            await SaveAsync(editor.Result);
        }
    }

    private async void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (ReservationsGrid.SelectedItem is not Reservation selected)
        {
            MessageBox.Show("Sélectionnez une réservation.", "Information",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var customers = await LoadCustomersAsync();
        var roomTypes = await LoadRoomTypesAsync();

        var editor = new ReservationEditWindow(selected, customers, roomTypes) { Owner = this };
        if (editor.ShowDialog() == true)
        {
            await SaveAsync(editor.Result);
        }
    }

    private void ReservationsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        Edit_Click(sender, e);
    }

    // Annulation : le statut passe à Cancelled, la réservation reste dans l'historique
    private async void Cancel_Click(object sender, RoutedEventArgs e)
    {

        if (!App.IsAdmin)
        {
            MessageBox.Show("Seul un administrateur peut effectuer cette action.", "Accès refusé",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (ReservationsGrid.SelectedItem is not Reservation selected)
        {
            MessageBox.Show("Sélectionnez une réservation.", "Information",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (selected.Status == ReservationStatus.Cancelled)
        {
            MessageBox.Show("Cette réservation est déjà annulée.", "Information",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var confirm = MessageBox.Show(
            $"Annuler la réservation de {selected.Customer.LastName} {selected.Customer.FirstName} " +
            $"(chambre {selected.Room.Number}) ?",
            "Confirmation",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (confirm != MessageBoxResult.Yes) return;

        try
        {
            using var context = App.CreateDbContext();
            await new ReservationService(context).CancelAsync(selected.Id);
            await LoadAsync();
        }
        catch (InvalidOperationException ex)
        {
            MessageBox.Show(ex.Message, "Annulation impossible",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception ex)
        {
            ShowError("Annulation impossible.", ex);
        }
    }

    private static void ShowError(string message, Exception ex)
    {
        MessageBox.Show($"{message}\n\n{ex.Message}", "Erreur",
            MessageBoxButton.OK, MessageBoxImage.Error);
    }

    private async void Voucher_Click(object sender, RoutedEventArgs e)
    {
        if (ReservationsGrid.SelectedItem is not Reservation selected)
        {
            MessageBox.Show("Sélectionnez une réservation.", "Information",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        try
        {
            using var context = App.CreateDbContext();
            byte[] pdf = await new ReservationPdfService(context).GenerateVoucherAsync(selected.Id);

            string path = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                $"Bon_reservation_{selected.Id}.pdf");

            await File.WriteAllBytesAsync(path, pdf);

            System.Diagnostics.Process.Start(
                new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            ShowError("Génération du PDF impossible.", ex);
        }
    }

    private async void Payments_Click(object sender, RoutedEventArgs e)
    {
        if (ReservationsGrid.SelectedItem is not Reservation selected)
        {
            MessageBox.Show("Sélectionnez une réservation.", "Information",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        try
        {
            using var context = App.CreateDbContext();
            var full = await context.Reservations.AsNoTracking()
                .Include(r => r.Customer)
                .FirstAsync(r => r.Id == selected.Id);

            new PaymentsWindow(full) { Owner = this }.ShowDialog();
            await LoadAsync();
        }
        catch (Exception ex)
        {
            ShowError("Impossible d'ouvrir les paiements.", ex);
        }
    }

    private async void ExportExcel_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Filter = "Classeur Excel (*.xlsx)|*.xlsx",
            FileName = $"reservations_{DateTime.Now:yyyyMMdd}.xlsx"
        };

        if (dialog.ShowDialog() != true) return;

        try
        {
            using var context = App.CreateDbContext();
            byte[] content = await new ExcelExportService(context).ExportReservationsAsync();
            await File.WriteAllBytesAsync(dialog.FileName, content);

            MessageBox.Show("Export Excel terminé.", "Export", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            ShowError("Export Excel impossible.", ex);
        }
    }

    private static SmtpSettings ReadSmtpSettings()
    {
        var s = App.Configuration.GetSection("Smtp");
        return new SmtpSettings
        {
            Host = s["Host"] ?? string.Empty,
            Port = int.TryParse(s["Port"], out var port) ? port : 587,
            EnableSsl = bool.TryParse(s["EnableSsl"], out var ssl) ? ssl : true,
            UserName = s["UserName"] ?? string.Empty,
            Password = s["Password"] ?? string.Empty,
            FromAddress = s["FromAddress"] ?? string.Empty,
            FromName = s["FromName"] ?? "JHT Stay"
        };
    }

    // Envoi asynchrone : un échec n'annule pas la réservation déjà enregistrée
    private static async Task SendConfirmationAsync(int reservationId)
    {
        try
        {
            using var context = App.CreateDbContext();
            await new EmailService(ReadSmtpSettings()).SendReservationConfirmationAsync(context, reservationId);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"La réservation est enregistrée, mais l'email de confirmation n'a pas pu être envoyé.\n\n{ex.Message}",
                "Email non envoyé", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
