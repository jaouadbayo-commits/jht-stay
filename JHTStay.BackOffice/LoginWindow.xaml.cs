using System.Windows;
using JHTStay.Data.Entities;
using JHTStay.Data.Services;

namespace JHTStay.BackOffice;

public partial class LoginWindow : Window
{
    private bool _setupMode;

    public Employee? LoggedInEmployee { get; private set; }

    public LoginWindow()
    {
        InitializeComponent();
        Loaded += async (_, _) => await InitAsync();
    }

    // Si aucun employé n'existe, l'écran propose de créer le premier administrateur
    private async Task InitAsync()
    {
        try
        {
            using var context = App.CreateDbContext();
            _setupMode = !await new EmployeeService(context).AnyAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Impossible de contacter la base de données.\n\n{ex.Message}", "Erreur",
                MessageBoxButton.OK, MessageBoxImage.Error);
            Close();
            return;
        }

        if (_setupMode)
        {
            Title = "JHT Stay - Premier administrateur";
            HintText.Text = "Aucun employé n'existe encore. Créez le compte administrateur.";
            SetupPanel.Visibility = Visibility.Visible;
            ActionButton.Content = "Créer et se connecter";
        }
    }

    private async void Action_Click(object sender, RoutedEventArgs e)
    {
        string email = EmailBox.Text.Trim();
        string password = PasswordBox.Password;

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
        {
            Warn("L'email et le mot de passe sont obligatoires.");
            return;
        }

        ActionButton.IsEnabled = false;
        try
        {
            using var context = App.CreateDbContext();
            var service = new EmployeeService(context);

            if (_setupMode)
            {
                if (string.IsNullOrWhiteSpace(FullNameBox.Text))
                {
                    Warn("Le nom complet est obligatoire.");
                    return;
                }

                await service.CreateAsync(FullNameBox.Text, email, password, EmployeeRole.Admin);
                _setupMode = false;
            }

            var employee = await service.AuthenticateAsync(email, password);
            if (employee is null)
            {
                Warn("Email ou mot de passe incorrect.");
                return;
            }

            LoggedInEmployee = employee;
            DialogResult = true;
        }
        catch (InvalidOperationException ex)
        {
            Warn(ex.Message);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Connexion impossible.\n\n{ex.Message}", "Erreur",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            ActionButton.IsEnabled = true;
        }
    }

    private static void Warn(string message)
    {
        MessageBox.Show(message, "Connexion", MessageBoxButton.OK, MessageBoxImage.Warning);
    }
}
