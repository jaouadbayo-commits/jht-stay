using System.Net;
using System.Net.Mail;
using JHTStay.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace JHTStay.Data.Services;

public class EmailService
{
    private readonly SmtpSettings _settings;

    public EmailService(SmtpSettings settings)
    {
        _settings = settings;
    }

    // Envoi asynchrone d'un email, avec pièce jointe optionnelle
    public async Task SendAsync(string to, string subject, string body,
        byte[]? attachment = null, string? attachmentName = null)
    {
        if (string.IsNullOrWhiteSpace(_settings.Host))
        {
            throw new InvalidOperationException("Le serveur SMTP n'est pas configuré.");
        }

        using var message = new MailMessage
        {
            From = new MailAddress(_settings.FromAddress, _settings.FromName),
            Subject = subject,
            Body = body,
            IsBodyHtml = false
        };
        message.To.Add(to);

        MemoryStream? stream = null;
        if (attachment is not null && attachmentName is not null)
        {
            stream = new MemoryStream(attachment);
            message.Attachments.Add(new Attachment(stream, attachmentName, "application/pdf"));
        }

        try
        {
            using var client = new SmtpClient(_settings.Host, _settings.Port)
            {
                EnableSsl = _settings.EnableSsl,
                Credentials = new NetworkCredential(_settings.UserName, _settings.Password)
            };

            await client.SendMailAsync(message);
        }
        finally
        {
            stream?.Dispose();
        }
    }

    // Email de confirmation avec le bon de réservation en pièce jointe
    public async Task SendReservationConfirmationAsync(JHTStayDbContext context, int reservationId)
    {
        var reservation = await context.Reservations.AsNoTracking()
            .Include(r => r.Customer)
            .Include(r => r.Room)
            .FirstOrDefaultAsync(r => r.Id == reservationId)
            ?? throw new InvalidOperationException("Réservation introuvable.");

        byte[] pdf = await new ReservationPdfService(context).GenerateVoucherAsync(reservationId);

        string subject = $"Confirmation de votre réservation n° {reservationId}";
        string body =
            $"Bonjour {reservation.Customer.FirstName},\n\n" +
            $"Votre réservation de la chambre {reservation.Room.Number} " +
            $"du {reservation.CheckIn:dd/MM/yyyy} au {reservation.CheckOut:dd/MM/yyyy} est confirmée.\n" +
            "Vous trouverez votre bon de réservation en pièce jointe.\n\n" +
            "À bientôt,\nJHT Stay";

        await SendAsync(reservation.Customer.Email, subject, body, pdf, $"Bon_reservation_{reservationId}.pdf");
    }
}
