using JHTStay.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace JHTStay.Data;

public class JHTStayDbContext : DbContext
{
    public JHTStayDbContext(DbContextOptions<JHTStayDbContext> options) : base(options) { }

    public DbSet<RoomType> RoomTypes => Set<RoomType>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<RoomType>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.PricePerNight).HasPrecision(10, 2);
        });

        modelBuilder.Entity<Room>(e =>
        {
            e.Property(x => x.Number).HasMaxLength(10).IsRequired();
            e.HasIndex(x => x.Number).IsUnique();
            e.HasOne(x => x.RoomType)
             .WithMany(t => t.Rooms)
             .HasForeignKey(x => x.RoomTypeId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Customer>(e => e.HasIndex(x => x.Email).IsUnique());
        modelBuilder.Entity<Employee>(e => e.HasIndex(x => x.Email).IsUnique());

        modelBuilder.Entity<Reservation>(e =>
        {
            e.Property(x => x.TotalPrice).HasPrecision(10, 2);
            e.HasOne(x => x.Customer)
             .WithMany(c => c.Reservations)
             .HasForeignKey(x => x.CustomerId)
             .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Room)
             .WithMany(r => r.Reservations)
             .HasForeignKey(x => x.RoomId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Payment>(e =>
        {
            e.Property(x => x.Amount).HasPrecision(10, 2);
            e.HasOne(x => x.Reservation)
             .WithMany(r => r.Payments)
             .HasForeignKey(x => x.ReservationId)
             .OnDelete(DeleteBehavior.Cascade);
        });
    }
}