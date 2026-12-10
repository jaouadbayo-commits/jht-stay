using JHTStay.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace JHTStay.Data.Services;

public class CsvImportService
{
    private readonly JHTStayDbContext _context;

    public CsvImportService(JHTStayDbContext context)
    {
        _context = context;
    }

    // Import des clients : colonnes Id;Nom;Prenom;Email;Telephone;DateCreation
    // Les lignes dont l'email existe déjà sont ignorées. Retourne (ajoutés, ignorés, erreurs).
    public async Task<(int Added, int Skipped, List<string> Errors)> ImportCustomersAsync(string csvText)
    {
        var lines = csvText.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
        var errors = new List<string>();
        int added = 0, skipped = 0;

        var existingEmails = (await _context.Customers.AsNoTracking()
            .Select(c => c.Email).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        for (int i = 1; i < lines.Length; i++)
        {
            var fields = SplitLine(lines[i]);
            if (fields.Count < 4)
            {
                errors.Add($"Ligne {i + 1} : colonnes insuffisantes.");
                continue;
            }

            string lastName = fields[1].Trim();
            string firstName = fields[2].Trim();
            string email = fields[3].Trim().ToLowerInvariant();
            string? phone = fields.Count > 4 ? fields[4].Trim() : null;

            if (string.IsNullOrWhiteSpace(lastName) || string.IsNullOrWhiteSpace(firstName) || !email.Contains('@'))
            {
                errors.Add($"Ligne {i + 1} : nom, prénom ou email invalide.");
                continue;
            }

            if (existingEmails.Contains(email))
            {
                skipped++;
                continue;
            }

            _context.Customers.Add(new Customer
            {
                LastName = lastName,
                FirstName = firstName,
                Email = email,
                Phone = string.IsNullOrWhiteSpace(phone) ? null : phone,
                CreatedAt = DateTime.UtcNow
            });
            existingEmails.Add(email);
            added++;
        }

        await _context.SaveChangesAsync();
        return (added, skipped, errors);
    }

    // Découpe une ligne CSV en gérant les champs entre guillemets
    private static List<string> SplitLine(string line)
    {
        var fields = new List<string>();
        var current = new System.Text.StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (inQuotes)
            {
                if (c == '"' && i + 1 < line.Length && line[i + 1] == '"')
                {
                    current.Append('"');
                    i++;
                }
                else if (c == '"')
                {
                    inQuotes = false;
                }
                else
                {
                    current.Append(c);
                }
            }
            else if (c == '"')
            {
                inQuotes = true;
            }
            else if (c == ';')
            {
                fields.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }

        fields.Add(current.ToString());
        return fields;
    }
}
