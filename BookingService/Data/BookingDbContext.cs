using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using BookingService.Entities;

namespace BookingService.Data;

public class BookingDbContext : DbContext
{
    public BookingDbContext(DbContextOptions<BookingDbContext> options) : base(options)
    {
    }

    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<BookingSeat> BookingSeats => Set<BookingSeat>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        var utcConverter = new ValueConverter<DateTime, DateTime>(
            v => v.Kind == DateTimeKind.Utc ? v : v.ToUniversalTime(),
            v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

        var nullableUtcConverter = new ValueConverter<DateTime?, DateTime?>(
            v => v.HasValue ? (v.Value.Kind == DateTimeKind.Utc ? v.Value : v.Value.ToUniversalTime()) : v,
            v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);

        modelBuilder.Entity<Booking>(entity =>
        {
            entity.HasKey(b => b.Id);

            entity.Property(b => b.UserId).IsRequired().HasMaxLength(100);
            entity.Property(b => b.MovieTitle).IsRequired().HasMaxLength(200);
            entity.Property(b => b.TheaterName).IsRequired().HasMaxLength(150);

            entity.Property(b => b.Status)
                .HasConversion<int>();

            entity.Property(b => b.TotalAmount)
                .HasPrecision(10, 2)
                .IsRequired();

            entity.Property(b => b.HoldExpiresAt).IsRequired().HasConversion(utcConverter);
            entity.Property(b => b.ShowStartTime).IsRequired().HasConversion(utcConverter);
            entity.Property(b => b.CreatedAt).IsRequired().HasConversion(utcConverter);
            entity.Property(b => b.UpdatedAt).IsRequired().HasConversion(utcConverter);
            entity.Property(b => b.PaidAt).HasConversion(nullableUtcConverter);
            entity.Property(b => b.ConfirmedAt).HasConversion(nullableUtcConverter);
            entity.Property(b => b.CancelledAt).HasConversion(nullableUtcConverter);

            entity.Property(b => b.IdempotencyKey).HasMaxLength(100);
            entity.Property(b => b.PaymentReference).HasMaxLength(64);
            entity.Property(b => b.LastError).HasMaxLength(500);
            entity.Property(b => b.ConfirmAttempts).HasDefaultValue(0);

            entity.Property(b => b.RowVersion).IsRowVersion();

            entity.HasIndex(b => new { b.Status, b.HoldExpiresAt })
                .HasDatabaseName("IX_Bookings_Status_HoldExpiresAt");
            entity.HasIndex(b => new { b.Status, b.UpdatedAt })
                .HasDatabaseName("IX_Bookings_Status_UpdatedAt");

            entity.HasIndex(b => new { b.UserId, b.IdempotencyKey })
                .IsUnique()
                .HasFilter("[IdempotencyKey] IS NOT NULL")
                .HasDatabaseName("UX_Bookings_UserId_IdempotencyKey");

            entity.HasMany(b => b.Seats)
                .WithOne(s => s.Booking)
                .HasForeignKey(s => s.BookingId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<BookingSeat>(entity =>
        {
            entity.HasKey(s => s.Id);

            entity.Property(s => s.SeatNumber).IsRequired().HasMaxLength(10);
            entity.Property(s => s.Category)
                .HasConversion<int>()
                .HasDefaultValue(SeatCategory.Regular);

            entity.Property(s => s.UnitPrice).HasPrecision(10, 2).IsRequired();
            entity.Property(s => s.IsActive).HasDefaultValue(true);

            entity.HasIndex(s => s.BookingId)
                .HasDatabaseName("IX_BookingSeats_BookingId");

            entity.HasIndex(s => new { s.ShowId, s.ShowSeatId })
                .IsUnique()
                .HasFilter("[IsActive] = 1")
                .HasDatabaseName("UX_BookingSeats_ActiveShowSeat");
        });
    }
}
