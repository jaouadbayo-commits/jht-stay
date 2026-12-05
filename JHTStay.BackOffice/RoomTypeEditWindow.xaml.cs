using System.Windows;
using JHTStay.Data.Entities;

namespace JHTStay.BackOffice;

public partial class RoomTypeEditWindow : Window
{
    public RoomType Result { get; }

    public RoomTypeEditWindow(RoomType? source)
    {
        InitializeComponent();

        Result = new RoomType
        {
            Id = source?.Id ?? 0,
            Name = source?.Name ?? string.Empty,
            Description = source?.Description,
            Capacity = source?.Capacity ?? 1,
            PricePerNight = source?.PricePerNight ?? 0,
            ImagePath = source?.ImagePath
        };

        Title = source is null ? "Nouveau type de chambre" : "Modifier le type de chambre";
        DataContext = Result;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        Result.Name = Result.Name.Trim();

        if (string.IsNullOrWhiteSpace(Result.Name))
        {
            MessageBox.Show("Le nom est obligatoire.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (Result.Capacity <= 0)
        {
            MessageBox.Show("La capacité doit être supérieure à 0.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (Result.PricePerNight < 0)
        {
            MessageBox.Show("Le prix ne peut pas être négatif.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        DialogResult = true;
    }
}