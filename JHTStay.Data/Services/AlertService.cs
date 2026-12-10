using JHTStay.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace JHTStay.Data.Services;

public class AlertService
{
    private readonly JHTStayDbContext _context;

    public AlertService(JHTStayDbContext context)
    {
        _context = context;
    }

    // Arrivées prévues demain (réservations confirmées ou en attente)
    public async Task<List<Reservation>> GetTomorrowArrivalsAsync()
    {
        var tomorrow = DateTime.Today.AddDays(1);

        return await _context.Reservations.AsNoTracking()
            .Include(r => r.Customer)
            .Include(r => r.Room)
            .Where(r => r.CheckIn == tomorrow &&
                (r.Status == ReservationStatus.Confirmed || r.Status == ReservationStatus.Pending))
            .OrderBy(r => r.Room.Number)
            .ToListAsync();
    }

    // Départs prévus aujourd'hui (séjours en cours ou confirmés)
    public async Task<List<Reservation>> GetTodayDeparturesAsync()
    {
        var today = DateTime.Today;

        return await _context.Reservations.AsNoTracking()
            .Include(r => r.Customer)
            .Include(r => r.Room)
            .Where(r => r.CheckOut == today &&
                (r.Status == ReservationStatus.Confirmed || r.Status == ReservationStatus.CheckedIn))
            .OrderBy(r => r.Room.Number)
            .ToListAsync();
    }
}
