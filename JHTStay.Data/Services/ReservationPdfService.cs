using JHTStay.Data.Entities;
using Microsoft.EntityFrameworkCore;
using QRCoder;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace JHTStay.Data.Services;

public class ReservationPdfService
{
    static ReservationPdfService()
    {
        // Licence gratuite pour un usage non commercial (projet d'étudiant)
        QuestPDF.Settings.License = LicenseType.Community;
    }

    private readonly JHTStayDbContext _context;

    public ReservationPdfService(JHTStayDbContext context)
    {
        _context = context;
    }

    // Retourne le contenu du PDF, sans l'écrire sur le disque
    public async Task<byte[]> GenerateVoucherAsync(int reservationId)
    {
        var r = await _context.Reservations
            .AsNoTracking()
            .Include(x => x.Customer)
            .Include(x => x.Room)
                .ThenInclude(room => room.RoomType)
            .FirstOrDefaultAsync(x => x.Id == reservationId)
            ?? throw new InvalidOperationException("Réservation introuvable.");

        byte[] qr = BuildQrCode($"JHTSTAY-RES-{r.Id}");
        int nights = (r.CheckOut.Date - r.CheckIn.Date).Days;

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);
                page.DefaultTextStyle(t => t.FontSize(11));

                page.Header().Column(col =>
                {
                    col.Item().Text("JHT Stay").FontSize(22).Bold();
                    col.Item().Text("Bon de réservation").FontSize(14);
                });

                page.Content().PaddingVertical(20).Column(col =>
                {
                    col.Spacing(6);
                    col.Item().Text($"Réservation n° {r.Id}").Bold();
                    col.Item().Text($"Client : {r.Customer.FirstName} {r.Customer.LastName}");
                    col.Item().Text($"Email : {r.Customer.Email}");
                    col.Item().Text($"Chambre : {r.Room.Number} ({r.Room.RoomType.Name})");
                    col.Item().Text($"Arrivée : {r.CheckIn:dd/MM/yyyy}");
                    col.Item().Text($"Départ : {r.CheckOut:dd/MM/yyyy}");
                    col.Item().Text($"Nombre de personnes : {r.Guests}");
                    col.Item().Text($"Statut : {r.Status}");
                    col.Item().Text($"Total : {nights} nuit(s), {r.TotalPrice:N2} €").Bold();
                    col.Item().PaddingTop(20).Width(150).Image(qr);
                    col.Item().Text("Présentez ce bon et le QR code à l'arrivée.").FontSize(9);
                });

                page.Footer().AlignCenter().Text(x =>
                {
                    x.Span("Généré le ");
                    x.Span(DateTime.Now.ToString("dd/MM/yyyy HH:mm"));
                });
            });
        }).GeneratePdf();
    }

    private static byte[] BuildQrCode(string content)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(content, QRCodeGenerator.ECCLevel.Q);
        var png = new PngByteQRCode(data);
        return png.GetGraphic(10);
    }
}
