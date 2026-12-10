using JHTStay.Data.Services;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using JHTStay.Data;
using JHTStay.Data.Entities;
using JHTStay.Data.Services;
using JHTStay.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace JHTStay.Web.Controllers;

public class ReservationsController : Controller
{
    private readonly JHTStayDbContext _context;

    public ReservationsController(JHTStayDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Search()
    {
        await LoadRoomTypesAsync();
        return View(new AvailabilitySearchViewModel
        {
            CheckIn = DateTime.Today.AddDays(1),
            CheckOut = DateTime.Today.AddDays(2)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Search(AvailabilitySearchViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await LoadRoomTypesAsync();
            return View(model);
        }

        if (model.CheckIn!.Value.Date < DateTime.Today)
        {
            ModelState.AddModelError("CheckIn", "La date d'arrivée ne peut pas être dans le passé.");
        }

        if (model.CheckOut!.Value.Date <= model.CheckIn.Value.Date)
        {
            ModelState.AddModelError("CheckOut", "La date de départ doit être après l'arrivée.");
        }

        if (!ModelState.IsValid)
        {
            await LoadRoomTypesAsync();
            return View(model);
        }

        return RedirectToAction(nameof(Results), new
        {
            checkIn = model.CheckIn.Value.ToString("yyyy-MM-dd"),
            checkOut = model.CheckOut.Value.ToString("yyyy-MM-dd"),
            roomTypeId = model.RoomTypeId,
            guests = model.Guests
        });
    }

    [HttpGet]
    public async Task<IActionResult> Results(DateTime checkIn, DateTime checkOut, int roomTypeId, int guests = 1)
    {
        var rooms = await new ReservationService(_context)
            .GetAvailableRoomsAsync(roomTypeId, checkIn, checkOut);

        var roomType = await _context.RoomTypes.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == roomTypeId);

        if (roomType is null) return NotFound();

        int nights = (checkOut.Date - checkIn.Date).Days;

        ViewBag.CheckIn = checkIn;
        ViewBag.CheckOut = checkOut;
        ViewBag.Guests = guests;
        ViewBag.Nights = nights;
        ViewBag.RoomType = roomType;
        ViewBag.TotalPrice = nights * roomType.PricePerNight;
        ViewBag.IsAuthenticated = User.Identity?.IsAuthenticated == true;

        return View(rooms);
    }

    private async Task LoadRoomTypesAsync()
    {
        var types = await _context.RoomTypes
            .AsNoTracking()
            .OrderBy(t => t.Name)
            .ToListAsync();

        ViewBag.RoomTypes = new SelectList(types, nameof(RoomType.Id), nameof(RoomType.Name));
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Confirm(int roomId, DateTime checkIn, DateTime checkOut, int guests = 1)
    {
        var room = await _context.Rooms.AsNoTracking()
            .Include(r => r.RoomType)
            .FirstOrDefaultAsync(r => r.Id == roomId);
        if (room is null) return NotFound();

        var service = new ReservationService(_context);
        bool available = await service.IsRoomAvailableAsync(roomId, checkIn, checkOut);
        if (!available)
        {
            TempData["Error"] = "Cette chambre vient d'être réservée. Merci de relancer la recherche.";
            return RedirectToAction(nameof(Search));
        }

        int nights = (checkOut.Date - checkIn.Date).Days;
        ViewBag.Room = room;
        ViewBag.CheckIn = checkIn;
        ViewBag.CheckOut = checkOut;
        ViewBag.Guests = guests;
        ViewBag.Nights = nights;
        ViewBag.Total = nights * room.RoomType.PricePerNight;
        return View();
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm(int roomId, DateTime checkIn, DateTime checkOut, int guests, bool confirmed)
    {
        if (!confirmed) return RedirectToAction(nameof(Search));

        int customerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var reservation = new Reservation
        {
            CustomerId = customerId,
            RoomId = roomId,
            CheckIn = checkIn.Date,
            CheckOut = checkOut.Date,
            Guests = guests,
            Status = ReservationStatus.Confirmed,
            CreatedAt = DateTime.UtcNow
        };

        try
        {
            await new ReservationService(_context).SaveAsync(reservation);
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Search));
        }

        return RedirectToAction(nameof(Done), new { id = reservation.Id });
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Done(int id)
    {
        var reservation = await _context.Reservations.AsNoTracking()
            .Include(r => r.Room)
            .FirstOrDefaultAsync(r => r.Id == id);
        if (reservation is null) return NotFound();

        return View(reservation);
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> My()
    {
        int customerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var reservations = await _context.Reservations.AsNoTracking()
            .Include(r => r.Room)
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.CheckIn)
            .ToListAsync();

        return View(reservations);
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Voucher(int id)
    {
        int customerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // Vérifie que la réservation appartient bien au client connecté
        bool owned = await _context.Reservations.AnyAsync(r => r.Id == id && r.CustomerId == customerId);
        if (!owned) return NotFound();

        byte[] pdf = await new ReservationPdfService(_context).GenerateVoucherAsync(id);
        return File(pdf, "application/pdf", $"Bon_reservation_{id}.pdf");
    }
}
