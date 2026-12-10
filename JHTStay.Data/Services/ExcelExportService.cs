using ClosedXML.Excel;
using JHTStay.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace JHTStay.Data.Services;

public class ExcelExportService
{
    private readonly JHTStayDbContext _context;

    public ExcelExportService(JHTStayDbContext context)
    {
        _context = context;
    }

    // Export des clients dans un fichier .xlsx
    public async Task<byte[]> ExportCustomersAsync()
    {
        var customers = await _context.Customers.AsNoTracking()
            .OrderBy(c => c.LastName)
            .ThenBy(c => c.FirstName)
            .ToListAsync();

        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Clients");

        string[] headers = { "Id", "Nom", "Prénom", "Email", "Téléphone", "Date de création" };
        for (int i = 0; i < headers.Length; i++)
        {
            ws.Cell(1, i + 1).Value = headers[i];
        }
        ws.Row(1).Style.Font.Bold = true;

        int row = 2;
        foreach (var c in customers)
        {
            ws.Cell(row, 1).Value = c.Id;
            ws.Cell(row, 2).Value = c.LastName;
            ws.Cell(row, 3).Value = c.FirstName;
            ws.Cell(row, 4).Value = c.Email;
            ws.Cell(row, 5).Value = c.Phone ?? string.Empty;
            ws.Cell(row, 6).Value = c.CreatedAt;
            ws.Cell(row, 6).Style.DateFormat.Format = "dd/MM/yyyy";
            row++;
        }

        ws.Columns().AdjustToContents();
        return ToBytes(workbook);
    }

    // Export des réservations dans un fichier .xlsx
    public async Task<byte[]> ExportReservationsAsync()
    {
        var reservations = await _context.Reservations.AsNoTracking()
            .Include(r => r.Customer)
            .Include(r => r.Room)
            .OrderByDescending(r => r.CheckIn)
            .ToListAsync();

        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Réservations");

        string[] headers = { "N°", "Nom", "Prénom", "Chambre", "Arrivée", "Départ", "Personnes", "Statut", "Total (€)" };
        for (int i = 0; i < headers.Length; i++)
        {
            ws.Cell(1, i + 1).Value = headers[i];
        }
        ws.Row(1).Style.Font.Bold = true;

        int row = 2;
        foreach (var r in reservations)
        {
            ws.Cell(row, 1).Value = r.Id;
            ws.Cell(row, 2).Value = r.Customer.LastName;
            ws.Cell(row, 3).Value = r.Customer.FirstName;
            ws.Cell(row, 4).Value = r.Room.Number;
            ws.Cell(row, 5).Value = r.CheckIn;
            ws.Cell(row, 5).Style.DateFormat.Format = "dd/MM/yyyy";
            ws.Cell(row, 6).Value = r.CheckOut;
            ws.Cell(row, 6).Style.DateFormat.Format = "dd/MM/yyyy";
            ws.Cell(row, 7).Value = r.Guests;
            ws.Cell(row, 8).Value = r.Status.ToString();
            ws.Cell(row, 9).Value = r.TotalPrice;
            ws.Cell(row, 9).Style.NumberFormat.Format = "#,##0.00";
            row++;
        }

        ws.Columns().AdjustToContents();
        return ToBytes(workbook);
    }

    private static byte[] ToBytes(XLWorkbook workbook)
    {
        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }
}
