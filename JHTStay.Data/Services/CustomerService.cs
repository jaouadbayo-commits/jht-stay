using JHTStay.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace JHTStay.Data.Services;

public class CustomerService
{
    private readonly JHTStayDbContext _context;

    public CustomerService(JHTStayDbContext context)
    {
        _context = context;
    }

    public async Task<(List<Customer> Items, int TotalCount)> GetPagedAsync(
        string? search, int page, int pageSize)
    {
        var query = _context.Customers.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(c =>
                c.LastName.Contains(term) ||
                c.FirstName.Contains(term) ||
                c.Email.Contains(term) ||
                (c.Phone != null && c.Phone.Contains(term)));
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderBy(c => c.LastName)
            .ThenBy(c => c.FirstName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    // Ajout si Id = 0, sinon mise à jour des coordonnées (le mot de passe n'est pas modifié ici)
    public async Task SaveAsync(Customer customer)
    {
        if (customer.Id == 0)
        {
            _context.Customers.Add(customer);
        }
        else
        {
            var existing = await _context.Customers.FindAsync(customer.Id)
                ?? throw new InvalidOperationException("Client introuvable.");

            existing.FirstName = customer.FirstName;
            existing.LastName = customer.LastName;
            existing.Email = customer.Email;
            existing.Phone = customer.Phone;
        }

        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var customer = await _context.Customers.FindAsync(id)
            ?? throw new InvalidOperationException("Client introuvable.");

        bool hasReservations = await _context.Reservations.AnyAsync(r => r.CustomerId == id);
        if (hasReservations)
        {
            throw new InvalidOperationException(
                "Impossible de supprimer ce client : il a des réservations.");
        }

        _context.Customers.Remove(customer);
        await _context.SaveChangesAsync();
    }
}
