using System.Windows;
using JHTStay.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace JHTStay.BackOffice;

public partial class App : Application
{
    public static IConfiguration Configuration { get; private set; } = null!;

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
            .Build();

        base.OnStartup(e);
    }
}
