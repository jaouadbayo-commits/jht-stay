using System.Windows;
using JHTStay.Data.Entities;

namespace JHTStay.BackOffice;

public partial class RoomEditWindow : Window
{
    public Room Result { get; }

    public RoomEditWindow(Room? source, List<RoomType> roomTypes)
    {
        InitializeComponent();

        Result = new Room
        {
            Id = source?.Id ?? 0,
            Number = source?.Number ?? string.Empty,
            Floor = source?.Floor ?? 0,
            IsActive = source?.IsActive ?? true,
            RoomTypeId = source?.RoomTypeId ?? roomTypes[0].Id
        };

        RoomTypeCombo.ItemsSource = roomTypes;
        Title = source is null ? "Nouvelle chambre" : "Modifier la chambre";
        DataContext = Result;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        Result.Number = Result.Number.Trim();

        if (string.IsNullOrWhiteSpace(Result.Number))
        {
            MessageBox.Show("Le numéro de chambre est obligatoire.", "Validation",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (Result.RoomTypeId <= 0)
        {
            MessageBox.Show("Choisissez un type de chambre.", "Validation",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        DialogResult = true;
    }
}
