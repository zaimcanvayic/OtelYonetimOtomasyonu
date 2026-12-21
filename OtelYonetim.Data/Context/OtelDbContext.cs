using Microsoft.EntityFrameworkCore;
using OtelYonetim.Entities.Models;

namespace OtelYonetim.Data.Context;

public class OtelDbContext : DbContext
{
    public OtelDbContext(DbContextOptions<OtelDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<RoomType> RoomTypes => Set<RoomType>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Guest> Guests => Set<Guest>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<ServiceDefinition> ServiceDefinitions => Set<ServiceDefinition>();
    public DbSet<FolioItem> FolioItems => Set<FolioItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<HousekeepingTask> HousekeepingTasks => Set<HousekeepingTask>();
    public DbSet<HotelSetting> HotelSettings => Set<HotelSetting>();
    public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(e =>
        {
            e.HasIndex(x => x.Username).IsUnique();
            e.Property(x => x.Username).HasMaxLength(64).IsRequired();
            e.Property(x => x.FullName).HasMaxLength(120).IsRequired();
            e.Property(x => x.PasswordHash).HasMaxLength(256).IsRequired();
            e.Property(x => x.Email).HasMaxLength(120);
            e.Property(x => x.Phone).HasMaxLength(32);
        });

        modelBuilder.Entity<RoomType>(e =>
        {
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Name).HasMaxLength(80).IsRequired();
            e.Property(x => x.Code).HasMaxLength(16).IsRequired();
            e.Property(x => x.BasePrice).HasPrecision(18, 2);
            e.Property(x => x.ColorHex).HasMaxLength(16);
        });

        modelBuilder.Entity<Room>(e =>
        {
            e.HasIndex(x => x.RoomNumber).IsUnique();
            e.Property(x => x.RoomNumber).HasMaxLength(16).IsRequired();
            e.Property(x => x.NightlyPrice).HasPrecision(18, 2);
            e.HasOne(x => x.RoomType)
                .WithMany(rt => rt.Rooms)
                .HasForeignKey(x => x.RoomTypeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Guest>(e =>
        {
            e.HasIndex(x => x.IdentityNumber);
            e.Property(x => x.FirstName).HasMaxLength(80).IsRequired();
            e.Property(x => x.LastName).HasMaxLength(80).IsRequired();
            e.Property(x => x.IdentityNumber).HasMaxLength(32).IsRequired();
            e.Property(x => x.Phone).HasMaxLength(32).IsRequired();
            e.Property(x => x.Email).HasMaxLength(120);
            e.Property(x => x.City).HasMaxLength(80);
            e.Property(x => x.Nationality).HasMaxLength(50);
            e.Ignore(x => x.FullName);
        });

        modelBuilder.Entity<Reservation>(e =>
        {
            e.HasIndex(x => x.ReservationCode).IsUnique();
            e.HasIndex(x => new { x.RoomId, x.CheckInDate, x.CheckOutDate });
            e.Property(x => x.ReservationCode).HasMaxLength(32).IsRequired();
            e.Property(x => x.RoomPricePerNight).HasPrecision(18, 2);
            e.Property(x => x.BoardPricePerNight).HasPrecision(18, 2);
            e.Property(x => x.SeasonalMultiplier).HasPrecision(8, 2);
            e.Property(x => x.PrePayment).HasPrecision(18, 2);
            e.Property(x => x.TotalAmount).HasPrecision(18, 2);
            e.Ignore(x => x.Nights);

            e.HasOne(x => x.Guest)
                .WithMany(g => g.Reservations)
                .HasForeignKey(x => x.GuestId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.Room)
                .WithMany(r => r.Reservations)
                .HasForeignKey(x => x.RoomId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.CreatedByUser)
                .WithMany()
                .HasForeignKey(x => x.CreatedByUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<ServiceDefinition>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(120).IsRequired();
            e.Property(x => x.Unit).HasMaxLength(32);
            e.Property(x => x.UnitPrice).HasPrecision(18, 2);
            e.Property(x => x.VatRate).HasPrecision(5, 2);
        });

        modelBuilder.Entity<FolioItem>(e =>
        {
            e.Property(x => x.Description).HasMaxLength(200).IsRequired();
            e.Property(x => x.Quantity).HasPrecision(12, 2);
            e.Property(x => x.UnitPrice).HasPrecision(18, 2);
            e.Property(x => x.VatRate).HasPrecision(5, 2);
            e.Property(x => x.SubTotal).HasPrecision(18, 2);
            e.Property(x => x.VatAmount).HasPrecision(18, 2);
            e.Property(x => x.TotalAmount).HasPrecision(18, 2);

            e.HasOne(x => x.Reservation)
                .WithMany(r => r.FolioItems)
                .HasForeignKey(x => x.ReservationId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.ServiceDefinition)
                .WithMany(s => s.FolioItems)
                .HasForeignKey(x => x.ServiceDefinitionId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.AddedByUser)
                .WithMany()
                .HasForeignKey(x => x.AddedByUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Payment>(e =>
        {
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.Property(x => x.ReferenceNo).HasMaxLength(80);
            e.HasOne(x => x.Reservation)
                .WithMany(r => r.Payments)
                .HasForeignKey(x => x.ReservationId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.ReceivedByUser)
                .WithMany()
                .HasForeignKey(x => x.ReceivedByUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Invoice>(e =>
        {
            e.HasIndex(x => x.InvoiceNumber).IsUnique();
            e.Property(x => x.InvoiceNumber).HasMaxLength(32).IsRequired();
            e.Property(x => x.SubTotal).HasPrecision(18, 2);
            e.Property(x => x.VatRate).HasPrecision(5, 2);
            e.Property(x => x.VatAmount).HasPrecision(18, 2);
            e.Property(x => x.DiscountAmount).HasPrecision(18, 2);
            e.Property(x => x.TotalAmount).HasPrecision(18, 2);
            e.Property(x => x.PaidAmount).HasPrecision(18, 2);
            e.Property(x => x.Balance).HasPrecision(18, 2);

            e.HasOne(x => x.Reservation)
                .WithMany(r => r.Invoices)
                .HasForeignKey(x => x.ReservationId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.Guest)
                .WithMany(g => g.Invoices)
                .HasForeignKey(x => x.GuestId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.IssuedByUser)
                .WithMany()
                .HasForeignKey(x => x.IssuedByUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<HousekeepingTask>(e =>
        {
            e.HasOne(x => x.Room)
                .WithMany(r => r.HousekeepingTasks)
                .HasForeignKey(x => x.RoomId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.AssignedToUser)
                .WithMany()
                .HasForeignKey(x => x.AssignedToUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<HotelSetting>(e =>
        {
            e.Property(x => x.HotelName).HasMaxLength(150).IsRequired();
            e.Property(x => x.DefaultVatRate).HasPrecision(5, 2);
            e.Property(x => x.SeasonalMultiplier).HasPrecision(8, 2);
            e.Property(x => x.EarlyCheckInFeePercent).HasPrecision(5, 2);
            e.Property(x => x.LateCheckOutFeePercent).HasPrecision(5, 2);
        });

        modelBuilder.Entity<ActivityLog>(e =>
        {
            e.Property(x => x.Username).HasMaxLength(64);
            e.Property(x => x.Module).HasMaxLength(80);
            e.Property(x => x.Action).HasMaxLength(120);
        });
    }
}
