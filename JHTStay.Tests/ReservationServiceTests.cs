using JHTStay.Data;
using JHTStay.Data.Entities;
using JHTStay.Data.Services;
using Microsoft.EntityFrameworkCore;

namespace JHTStay.Tests;

public class ReservationServiceTests
{
    private static JHTStayDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<JHTStayDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new JHTStayDbContext(options);
    }

    // Jeu de données : une chambre à 100 € la nuit, une réservation du 10 au 13 janvier
    private static async Task<(JHTStayDbContext Ctx, int RoomId, int CustomerId)> SeedAsync()
    {
        var ctx = CreateContext();

        var type = new RoomType { Name = "Simple", Capacity = 2, PricePerNight = 100m };
        var room = new Room { Number = "101", Floor = 1, RoomType = type };
        var customer = new Customer { FirstName = "Jean", LastName = "Dupont", Email = "jean@test.com" };

        ctx.RoomTypes.Add(type);
        ctx.Rooms.Add(room);
        ctx.Customers.Add(customer);
        ctx.Reservations.Add(new Reservation
        {
            Room = room,
            Customer = customer,
            CheckIn = new DateTime(2027, 1, 10),
            CheckOut = new DateTime(2027, 1, 13),
            Guests = 2,
            Status = ReservationStatus.Confirmed
        });
        await ctx.SaveChangesAsync();

        return (ctx, room.Id, customer.Id);
    }

    [Fact]
    public async Task Chambre_occupee_sur_une_periode_qui_chevauche_est_indisponible()
    {
        var (ctx, roomId, _) = await SeedAsync();
        var service = new ReservationService(ctx);

        bool available = await service.IsRoomAvailableAsync(
            roomId, new DateTime(2027, 1, 12), new DateTime(2027, 1, 15));

        Assert.False(available);
    }

    [Fact]
    public async Task Depart_le_jour_de_l_arrivee_suivante_est_autorise()
    {
        var (ctx, roomId, _) = await SeedAsync();
        var service = new ReservationService(ctx);

        bool available = await service.IsRoomAvailableAsync(
            roomId, new DateTime(2027, 1, 13), new DateTime(2027, 1, 15));

        Assert.True(available);
    }

    [Fact]
    public async Task Reservation_annulee_ne_bloque_pas_la_chambre()
    {
        var (ctx, roomId, _) = await SeedAsync();
        var reservation = await ctx.Reservations.FirstAsync();
        reservation.Status = ReservationStatus.Cancelled;
        await ctx.SaveChangesAsync();

        bool available = await new ReservationService(ctx).IsRoomAvailableAsync(
            roomId, new DateTime(2027, 1, 11), new DateTime(2027, 1, 12));

        Assert.True(available);
    }

    [Fact]
    public async Task Prix_calcule_selon_le_nombre_de_nuits()
    {
        var (ctx, roomId, _) = await SeedAsync();

        decimal price = await new ReservationService(ctx).CalculatePriceAsync(
            roomId, new DateTime(2027, 2, 1), new DateTime(2027, 2, 4));

        Assert.Equal(300m, price);
    }

    [Fact]
    public async Task Sauvegarde_refusee_si_chambre_occupee()
    {
        var (ctx, roomId, customerId) = await SeedAsync();
        var service = new ReservationService(ctx);

        var conflict = new Reservation
        {
            RoomId = roomId,
            CustomerId = customerId,
            CheckIn = new DateTime(2027, 1, 11),
            CheckOut = new DateTime(2027, 1, 12),
            Guests = 1,
            Status = ReservationStatus.Confirmed
        };

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.SaveAsync(conflict));
    }
}
