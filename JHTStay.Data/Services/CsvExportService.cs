using System.Text;
using JHTStay.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace JHTStay.Data.Services;

public class CsvExportService
{
    private readonly JHTStayDbContext _context;

    public CsvExportService(JHTStayDbContext context)
    {
        _context = context;
    }

    // Export des clients au format CSV (séparateur point-virgule, adapté à Excel en français)
    public async Task<string> ExportCustomersAsync()
    {
        var customers = await _context.Customers.AsNoTracking()
            .OrderBy(c => c.LastName)
            .ThenBy(c => c.FirstName)
            .ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine("Id;Nom;Prenom;Email;Telephone;DateCreation");

        foreach (var c in customers)
        {
            sb.AppendLine(string.Join(";",
                c.Id,
                Escape(c.LastName),
                Escape(c.FirstName),
                Escape(c.Email),
                Escape(c.Phone ?? string.Empty),
                c.CreatedAt.ToString("yyyy-MM-dd")));
        }

        return sb.ToString();
    }

    // Protège les valeurs contenant des séparateurs, guillemets ou retours à la ligne
    private static string Escape(string value)
    {
        if (value.Contains(';') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
        {
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
        return value;
    }
}
