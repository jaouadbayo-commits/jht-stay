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
}
