using System.Windows;
using JHTStay.Data.Entities;

namespace JHTStay.BackOffice;

public partial class EmployeeEditWindow : Window
{
    private readonly bool _isNew;

    // Copie de travail : l'annulation ne modifie pas la liste
    public Employee Result { get; }

    // Mot de passe saisi (null = ne pas le changer en modification)
    public string? NewPassword { get; private set; }

    public EmployeeEditWindow(Employee? source)
    {
        InitializeComponent();

        _isNew = source is null;
        Result = new Employee
        {
            Id = source?.Id ?? 0,
            FullName = source?.FullName ?? string.Empty,
            Email = source?.Email ?? string.Empty,
            Role = source?.Role ?? EmployeeRole.Receptionist,
            IsActive = source?.IsActive ?? true
        };

        RoleCombo.ItemsSource = Enum.GetValues<EmployeeRole>();
        RoleCombo.SelectedItem = Result.Role;

        PasswordHint.Text = _isNew
            ? "Mot de passe * (8 caractères minimum)"
            : "Nouveau mot de passe (laisser vide pour ne pas le changer)";

        Title = _isNew ? "Nouvel employé" : "Modifier l'employé";
        DataContext = Result;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        Result.FullName = Result.FullName.Trim();
        Result.Email = Result.Email.Trim();

        if (string.IsNullOrWhiteSpace(Result.FullName) ||
            string.IsNullOrWhiteSpace(Result.Email) || !Result.Email.Contains('@'))
        {
            Warn("Le nom et un email valide sont obligatoires.");
            return;
        }

        if (RoleCombo.SelectedItem is not EmployeeRole role)
        {
            Warn("Choisissez un rôle.");
            return;
        }

        string password = PasswordBox.Password;
        if (_isNew && password.Length < 8)
        {
            Warn("Le mot de passe doit contenir au moins 8 caractères.");
            return;
        }

        Result.Role = role;
        NewPassword = string.IsNullOrEmpty(password) ? null : password;
        DialogResult = true;
    }

    private static void Warn(string message)
    {
        MessageBox.Show(message, "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
    }
}
