using JHTStay.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace JHTStay.Data.Services;

public class RoomTypeService
{
    private readonly JHTStayDbContext _context;

    public RoomTypeService(JHTStayDbContext context)
    {
        _context = context;
    }

    // Liste filtrée, triée et paginée
    public async Task<(List<RoomType> Items, int TotalCount)> GetPagedAsync(
        string? search, int page, int pageSize)
    {
        var query = _context.RoomTypes.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(t => t.Name.Contains(term) || (t.Description != null && t.Description.Contains(term)));
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderBy(t => t.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    public async Task<RoomType?> GetByIdAsync(int id)
    {
        return await _context.RoomTypes.FindAsync(id);
    }

    // Ajout si Id = 0, sinon modification
    public async Task SaveAsync(RoomType roomType)
    {
        if (roomType.Id == 0)
        {
            _context.RoomTypes.Add(roomType);
        }
        else
        {
            _context.RoomTypes.Update(roomType);
        }

        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var roomType = await _context.RoomTypes.FindAsync(id)
            ?? throw new InvalidOperationException("Type de chambre introuvable.");

        bool hasRooms = await _context.Rooms.AnyAsync(r => r.RoomTypeId == id);
        if (hasRooms)
        {
            throw new InvalidOperationException(
                "Impossible de supprimer ce type : des chambres y sont rattachées.");
        }

        _context.RoomTypes.Remove(roomType);
        await _context.SaveChangesAsync();
    }
}