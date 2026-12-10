using JHTStay.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace JHTStay.Data.Services;

public class PaymentService
{
    private readonly JHTStayDbContext _context;

    public PaymentService(JHTStayDbContext context)
    {
        _context = context;
    }

    // Montant déjà payé sur la réservation
    public async Task<decimal> GetPaidAmountAsync(int reservationId)
    {
        return await _context.Payments
            .Where(p => p.ReservationId == reservationId)
            .SumAsync(p => (decimal?)p.Amount) ?? 0m;
    }

    // Reste à payer = prix total - déjà payé
    public async Task<decimal> GetBalanceAsync(int reservationId)
    {
        var reservation = await _context.Reservations.AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == reservationId)
            ?? throw new InvalidOperationException("Réservation introuvable.");

        decimal paid = await GetPaidAmountAsync(reservationId);
        return reservation.TotalPrice - paid;
    }

    public async Task<List<Payment>> GetPaymentsAsync(int reservationId)
    {
        return await _context.Payments.AsNoTracking()
            .Where(p => p.ReservationId == reservationId)
            .OrderByDescending(p => p.PaidAt)
            .ToListAsync();
    }

    public async Task AddPaymentAsync(int reservationId, decimal amount, PaymentMethod method)
    {
        if (amount <= 0)
        {
            throw new InvalidOperationException("Le montant doit être supérieur à 0.");
        }

        var reservation = await _context.Reservations.AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == reservationId)
            ?? throw new InvalidOperationException("Réservation introuvable.");

        if (reservation.Status == ReservationStatus.Cancelled)
        {
            throw new InvalidOperationException("Impossible d'encaisser une réservation annulée.");
        }

        decimal balance = reservation.TotalPrice - await GetPaidAmountAsync(reservationId);
        if (amount > balance)
        {
            throw new InvalidOperationException(
                $"Le montant dépasse le reste à payer ({balance:N2} €).");
        }

        _context.Payments.Add(new Payment
        {
            ReservationId = reservationId,
            Amount = amount,
            Method = method,
            PaidAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync();
    }
}
