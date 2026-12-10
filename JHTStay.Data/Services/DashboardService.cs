using JHTStay.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace JHTStay.Data.Services;

public class DashboardService
{
    private readonly JHTStayDbContext _context;

    public DashboardService(JHTStayDbContext context)
    {
        _context = context;
    }

    // Réservations actives aujourd'hui (séjour en cours, confirmé ou en attente)
    public async Task<int> GetActiveReservationsTodayAsync()
    {
        var today = DateTime.Today;

        return await _context.Reservations.AsNoTracking()
            .CountAsync(r => r.CheckIn <= today && r.CheckOut > today &&
                (r.Status == ReservationStatus.Confirmed ||
                 r.Status == ReservationStatus.Pending ||
                 r.Status == ReservationStatus.CheckedIn));
    }

    // Montant encaissé sur le mois en cours
    public async Task<decimal> GetRevenueThisMonthAsync()
    {
        var start = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        var end = start.AddMonths(1);

        return await _context.Payments.AsNoTracking()
            .Where(p => p.PaidAt >= start && p.PaidAt < end)
            .SumAsync(p => (decimal?)p.Amount) ?? 0m;
    }

    // Taux d'occupation de ce soir : chambres occupées / chambres actives
    public async Task<(int Occupied, int Active, double Rate)> GetOccupancyTodayAsync()
    {
        var today = DateTime.Today;

        int active = await _context.Rooms.AsNoTracking().CountAsync(r => r.IsActive);

        int occupied = await _context.Reservations.AsNoTracking()
            .Where(r => r.CheckIn <= today && r.CheckOut > today &&
                (r.Status == ReservationStatus.Confirmed ||
                 r.Status == ReservationStatus.Pending ||
                 r.Status == ReservationStatus.CheckedIn))
            .Select(r => r.RoomId)
            .Distinct()
            .CountAsync();

        double rate = active == 0 ? 0 : (double)occupied / active;
        return (occupied, active, rate);
    }
}
