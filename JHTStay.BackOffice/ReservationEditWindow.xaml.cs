using System.Windows;
using System.Windows.Controls;
using JHTStay.Data.Entities;
using JHTStay.Data.Services;
using Microsoft.EntityFrameworkCore;

namespace JHTStay.BackOffice;

public partial class ReservationEditWindow : Window
{
    // Élément de la liste déroulante des clients
    public record CustomerChoice(int Id, string Label);

    // Copie de travail : l'annulation ne modifie pas la liste
    public Reservation Result { get; }

    private readonly List<RoomType> _roomTypes;
    private readonly int? _originalRoomId;
    private readonly int? _originalTypeId;
    private bool _initialized;

    public ReservationEditWindow(Reservation? source, List<Customer> customers, List<RoomType> roomTypes)
    {
        InitializeComponent();

        _roomTypes = roomTypes;
        _originalRoomId = source?.RoomId;
        _originalTypeId = source?.Room?.RoomTypeId;

        Result = new Reservation
        {
            Id = source?.Id ?? 0,
            CustomerId = source?.CustomerId ?? customers[0].Id,
            RoomId = source?.RoomId ?? 0,
            CheckIn = source?.CheckIn ?? DateTime.Today,
            CheckOut = source?.CheckOut ?? DateTime.Today.AddDays(1),
            Guests = source?.Guests ?? 1,
            Status = source?.Status ?? ReservationStatus.Confirmed,
            CreatedAt = source?.CreatedAt ?? DateTime.UtcNow
        };

        CustomerCombo.ItemsSource = customers
            .Select(c => new CustomerChoice(c.Id, $"{c.LastName} {c.FirstName}"))
            .ToList();
        CustomerCombo.SelectedValue = Result.CustomerId;

        RoomTypeCombo.ItemsSource = roomTypes;
        RoomTypeCombo.SelectedValue = _originalTypeId ?? roomTypes[0].Id;

        StatusCombo.ItemsSource = Enum.GetValues<ReservationStatus>();
        StatusCombo.SelectedItem = Result.Status;

        CheckInPicker.SelectedDate = Result.CheckIn;
        CheckOutPicker.SelectedDate = Result.CheckOut;
        GuestsBox.Text = Result.Guests.ToString();

        Title = source is null ? "Nouvelle réservation" : "Modifier la réservation";
        _initialized = true;
        _ = RefreshRoomsAsync(_originalRoomId);
    }

    private async void Criteria_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!_initialized) return;
        await RefreshRoomsAsync(null);
    }

    // Recharge les chambres libres et le prix selon le type et les dates
    private async Task RefreshRoomsAsync(int? keepRoomId)
    {
        if (RoomTypeCombo.SelectedValue is not int typeId) return;

        int? previous = RoomCombo.SelectedValue is int current ? current : (int?)null;

        if (CheckInPicker.SelectedDate is not DateTime checkIn ||
            CheckOutPicker.SelectedDate is not DateTime checkOut)
        {
            RoomCombo.ItemsSource = null;
            PriceText.Text = "Choisissez les dates d'arrivée et de départ.";
            return;
        }

        if (checkOut.Date <= checkIn.Date)
        {
            RoomCombo.ItemsSource = null;
            PriceText.Text = "Le départ doit être après l'arrivée.";
            return;
        }

        try
        {
            using var context = App.CreateDbContext();
            var rooms = await new ReservationService(context)
                .GetAvailableRoomsAsync(typeId, checkIn, checkOut);

            // En modification, la requête exclut la chambre actuelle si les dates chevauchent
            // l'ancienne réservation : on la réintègre pour qu'elle reste sélectionnable
            if (_originalRoomId is int origId && _originalTypeId == typeId && rooms.All(r => r.Id != origId))
            {
                var original = await context.Rooms
                    .AsNoTracking()
                    .Include(r => r.RoomType)
                    .FirstOrDefaultAsync(r => r.Id == origId);

                if (original is not null) rooms.Insert(0, original);
            }

            var roomType = _roomTypes.First(t => t.Id == typeId);
            int nights = (checkOut.Date - checkIn.Date).Days;

            RoomCombo.ItemsSource = rooms;

            int? keep = keepRoomId ?? previous;
            if (keep is int k && rooms.Any(r => r.Id == k))
                RoomCombo.SelectedValue = k;
            else if (rooms.Count > 0)
                RoomCombo.SelectedIndex = 0;
            else
                RoomCombo.SelectedIndex = -1;

            PriceText.Text = rooms.Count == 0
                ? "Aucune chambre libre de ce type sur cette période."
                : $"{nights} nuit(s) x {roomType.PricePerNight:N2} € = {nights * roomType.PricePerNight:N2} €";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Impossible de charger les chambres libres.\n\n{ex.Message}", "Erreur",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (CustomerCombo.SelectedValue is not int customerId)
        {
            Warn("Choisissez un client.");
            return;
        }

        if (RoomCombo.SelectedValue is not int roomId)
        {
            Warn("Choisissez une chambre libre.");
            return;
        }

        if (CheckInPicker.SelectedDate is not DateTime checkIn ||
            CheckOutPicker.SelectedDate is not DateTime checkOut)
        {
            Warn("Choisissez les dates d'arrivée et de départ.");
            return;
        }

        if (checkOut.Date <= checkIn.Date)
        {
            Warn("La date de départ doit être après l'arrivée.");
            return;
        }

        if (!int.TryParse(GuestsBox.Text, out int guests) || guests <= 0)
        {
            Warn("Le nombre de personnes doit être un entier positif.");
            return;
        }

        if (StatusCombo.SelectedItem is not ReservationStatus status)
        {
            Warn("Choisissez un statut.");
            return;
        }

        Result.CustomerId = customerId;
        Result.RoomId = roomId;
        Result.CheckIn = checkIn.Date;
        Result.CheckOut = checkOut.Date;
        Result.Guests = guests;
        Result.Status = status;

        DialogResult = true;
    }

    private static void Warn(string message)
    {
        MessageBox.Show(message, "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
    }
}
