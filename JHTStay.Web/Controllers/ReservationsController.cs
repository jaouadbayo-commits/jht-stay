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
}
