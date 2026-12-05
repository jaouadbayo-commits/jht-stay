using JHTStay.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace JHTStay.Data.Services;

public class RoomService
{
    private readonly JHTStayDbContext _context;

    public RoomService(JHTStayDbContext context)
    {
        _context = context;
    }

    public async Task<(List<Room> Items, int TotalCount)> GetPagedAsync(
        string? search, int page, int pageSize)
    {
        var query = _context.Rooms
            .AsNoTracking()
            .Include(r => r.RoomType)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(r => r.Number.Contains(term) || r.RoomType.Name.Contains(term));
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderBy(r => r.Number)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    // Ajout si Id = 0, sinon mise à jour des champs modifiables
    public async Task SaveAsync(Room room)
    {
        if (room.Id == 0)
        {
            _context.Rooms.Add(room);
        }
        else
        {
            var existing = await _context.Rooms.FindAsync(room.Id)
                ?? throw new InvalidOperationException("Chambre introuvable.");

            existing.Number = room.Number;
            existing.Floor = room.Floor;
            existing.IsActive = room.IsActive;
            existing.RoomTypeId = room.RoomTypeId;
        }

        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var room = await _context.Rooms.FindAsync(id)
            ?? throw new InvalidOperationException("Chambre introuvable.");

        bool hasReservations = await _context.Reservations.AnyAsync(r => r.RoomId == id);
        if (hasReservations)
        {
            throw new InvalidOperationException(
                "Impossible de supprimer cette chambre : elle a des réservations.");
        }

        _context.Rooms.Remove(room);
        await _context.SaveChangesAsync();
    }
}
