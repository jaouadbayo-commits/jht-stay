using System.Data;
using JHTStay.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace JHTStay.Data.Services;

public class ReservationService
{
    private readonly JHTStayDbContext _context;

    public ReservationService(JHTStayDbContext context)
    {
        _context = context;
    }

    public async Task<(List<Reservation> Items, int TotalCount)> GetPagedAsync(
        string? search, int page, int pageSize)
    {
        var query = _context.Reservations
            .AsNoTracking()
            .Include(r => r.Customer)
            .Include(r => r.Room)
                .ThenInclude(room => room.RoomType)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(r =>
                r.Customer.LastName.Contains(term) ||
                r.Customer.FirstName.Contains(term) ||
                r.Room.Number.Contains(term));
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(r => r.CheckIn)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    // Vérifie qu'une chambre est libre sur la période (départ exclu)
    public async Task<bool> IsRoomAvailableAsync(
        int roomId, DateTime checkIn, DateTime checkOut, int? excludeReservationId = null)
    {
        return !await _context.Reservations.AnyAsync(r =>
            r.RoomId == roomId &&
            r.Status != ReservationStatus.Cancelled &&
            (excludeReservationId == null || r.Id != excludeReservationId) &&
            checkIn < r.CheckOut &&
            checkOut > r.CheckIn);
    }

    public async Task<List<Room>> GetAvailableRoomsAsync(
        int roomTypeId, DateTime checkIn, DateTime checkOut)
    {
        return await _context.Rooms
            .AsNoTracking()
            .Include(r => r.RoomType)
            .Where(r => r.IsActive && r.RoomTypeId == roomTypeId &&
                !r.Reservations.Any(res =>
                    res.Status != ReservationStatus.Cancelled &&
                    checkIn < res.CheckOut &&
                    checkOut > res.CheckIn))
            .OrderBy(r => r.Number)
            .ToListAsync();
    }

    public async Task<decimal> CalculatePriceAsync(int roomId, DateTime checkIn, DateTime checkOut)
    {
        var room = await _context.Rooms
            .Include(r => r.RoomType)
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == roomId)
            ?? throw new InvalidOperationException("Chambre introuvable.");

        int nights = (checkOut.Date - checkIn.Date).Days;
        return nights * room.RoomType.PricePerNight;
    }

    // Création ou modification. La vérification et l'enregistrement sont dans une transaction
    // Serializable : deux réservations simultanées sur la même chambre ne peuvent pas passer.
    public async Task SaveAsync(Reservation reservation)
    {
        if (reservation.CheckOut.Date <= reservation.CheckIn.Date)
        {
            throw new InvalidOperationException("La date de départ doit être après la date d'arrivée.");
        }

        if (reservation.Guests <= 0)
        {
            throw new InvalidOperationException("Le nombre de personnes doit être supérieur à 0.");
        }

        decimal price = await CalculatePriceAsync(
            reservation.RoomId, reservation.CheckIn, reservation.CheckOut);

        await using var transaction = await _context.Database
            .BeginTransactionAsync(IsolationLevel.Serializable);

        bool available = await IsRoomAvailableAsync(
            reservation.RoomId, reservation.CheckIn, reservation.CheckOut,
            reservation.Id == 0 ? null : reservation.Id);

        if (!available)
        {
            throw new InvalidOperationException("Cette chambre n'est pas disponible sur cette période.");
        }

        reservation.TotalPrice = price;

        if (reservation.Id == 0)
        {
            _context.Reservations.Add(reservation);
        }
        else
        {
            var existing = await _context.Reservations.FindAsync(reservation.Id)
                ?? throw new InvalidOperationException("Réservation introuvable.");

            existing.CheckIn = reservation.CheckIn;
            existing.CheckOut = reservation.CheckOut;
            existing.Guests = reservation.Guests;
            existing.RoomId = reservation.RoomId;
            existing.CustomerId = reservation.CustomerId;
            existing.Status = reservation.Status;
            existing.TotalPrice = reservation.TotalPrice;
        }

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task CancelAsync(int reservationId)
    {
        var reservation = await _context.Reservations.FindAsync(reservationId)
            ?? throw new InvalidOperationException("Réservation introuvable.");

        reservation.Status = ReservationStatus.Cancelled;
        await _context.SaveChangesAsync();
    }
}
