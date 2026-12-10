using JHTStay.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace JHTStay.Data.Services;

public class EmployeeService
{
    private readonly JHTStayDbContext _context;

    public EmployeeService(JHTStayDbContext context)
    {
        _context = context;
    }

    public Task<bool> AnyAsync() => _context.Employees.AnyAsync();

    // Retourne l'employé si l'email et le mot de passe sont corrects et le compte actif
    public async Task<Employee?> AuthenticateAsync(string email, string password)
    {
        string normalized = email.Trim().ToLowerInvariant();
        var employee = await _context.Employees.AsNoTracking()
            .FirstOrDefaultAsync(e => e.Email == normalized && e.IsActive);

        if (employee is null) return null;

        return BCrypt.Net.BCrypt.Verify(password, employee.PasswordHash) ? employee : null;
    }

    public async Task<(List<Employee> Items, int TotalCount)> GetPagedAsync(
        string? search, int page, int pageSize)
    {
        var query = _context.Employees.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(e => e.FullName.Contains(term) || e.Email.Contains(term));
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderBy(e => e.FullName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    public async Task CreateAsync(string fullName, string email, string password, EmployeeRole role)
    {
        if (password.Length < 8)
        {
            throw new InvalidOperationException("Le mot de passe doit contenir au moins 8 caractères.");
        }

        _context.Employees.Add(new Employee
        {
            FullName = fullName.Trim(),
            Email = email.Trim().ToLowerInvariant(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            Role = role,
            IsActive = true
        });

        await _context.SaveChangesAsync();
    }

    // Modifie les informations. Le mot de passe n'est changé que s'il est saisi.
    public async Task UpdateAsync(int id, string fullName, string email, EmployeeRole role,
        bool isActive, string? newPassword)
    {
        var employee = await _context.Employees.FindAsync(id)
            ?? throw new InvalidOperationException("Employé introuvable.");

        bool losesAdmin = employee.Role == EmployeeRole.Admin &&
            (role != EmployeeRole.Admin || !isActive);

        if (losesAdmin)
        {
            bool otherAdmin = await _context.Employees.AnyAsync(e =>
                e.Id != id && e.Role == EmployeeRole.Admin && e.IsActive);

            if (!otherAdmin)
            {
                throw new InvalidOperationException(
                    "Il doit rester au moins un administrateur actif.");
            }
        }

        if (!string.IsNullOrEmpty(newPassword))
        {
            if (newPassword.Length < 8)
            {
                throw new InvalidOperationException("Le mot de passe doit contenir au moins 8 caractères.");
            }
            employee.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
        }

        employee.FullName = fullName.Trim();
        employee.Email = email.Trim().ToLowerInvariant();
        employee.Role = role;
        employee.IsActive = isActive;

        await _context.SaveChangesAsync();
    }
}
