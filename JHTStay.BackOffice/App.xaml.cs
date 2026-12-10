using Microsoft.Extensions.Configuration.EnvironmentVariables;
using System.Windows;
using JHTStay.Data;
using JHTStay.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace JHTStay.BackOffice;

public partial class App : Application
{
    public static IConfiguration Configuration { get; private set; } = null!;

    // Employé connecté, utilisable par les écrans (ex. gestion des droits plus tard)
    public static Employee? CurrentEmployee { get; private set; }

    public static JHTStayDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<JHTStayDbContext>()
            .UseSqlServer(Configuration.GetConnectionString("Default"))
            .Options;

        return new JHTStayDbContext(options);
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        Configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false)
            .AddEnvironmentVariables()
            .Build();

        base.OnStartup(e);

        DispatcherUnhandledException += (_, args) =>
        {
            JHTStay.Data.Services.LogService.Error("Exception non gérée (interface)", args.Exception);
        };
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            JHTStay.Data.Services.LogService.Error("Exception non gérée (domaine)", args.ExceptionObject as Exception);
        };

        JHTStay.Data.Services.LogService.Info("Démarrage du back-office");

        // Évite la fermeture de l'application à la fermeture de la fenêtre de connexion
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        var login = new LoginWindow();
        if (login.ShowDialog() != true || login.LoggedInEmployee is null)
        {
            Shutdown();
            return;
        }

        CurrentEmployee = login.LoggedInEmployee;

        var main = new MainWindow();
        MainWindow = main;
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        main.Show();
    }

    // Règle d'accès : seul l'Admin peut gérer les tarifs et les employés
    public static bool IsAdmin => CurrentEmployee?.Role == EmployeeRole.Admin;
}
