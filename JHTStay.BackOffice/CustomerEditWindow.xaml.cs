using System.Windows;
using JHTStay.Data.Entities;

namespace JHTStay.BackOffice;

public partial class CustomerEditWindow : Window
{
    // Copie de travail : l'annulation ne modifie pas la liste
    public Customer Result { get; }

    public CustomerEditWindow(Customer? source)
    {
        InitializeComponent();

        Result = new Customer
        {
            Id = source?.Id ?? 0,
            FirstName = source?.FirstName ?? string.Empty,
            LastName = source?.LastName ?? string.Empty,
            Email = source?.Email ?? string.Empty,
            Phone = source?.Phone,
            PasswordHash = source?.PasswordHash ?? string.Empty,
            CreatedAt = source?.CreatedAt ?? DateTime.UtcNow
        };

        Title = source is null ? "Nouveau client" : "Modifier le client";
        DataContext = Result;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        Result.FirstName = Result.FirstName.Trim();
        Result.LastName = Result.LastName.Trim();
        Result.Email = Result.Email.Trim().ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(Result.LastName) || string.IsNullOrWhiteSpace(Result.FirstName))
        {
            MessageBox.Show("Le nom et le prénom sont obligatoires.", "Validation",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!Result.Email.Contains('@'))
        {
            MessageBox.Show("Saisissez une adresse email valide.", "Validation",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        DialogResult = true;
    }
}
