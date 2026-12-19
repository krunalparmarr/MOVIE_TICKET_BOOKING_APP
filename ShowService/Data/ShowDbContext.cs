using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using ShowService.Entities;

namespace ShowService.Data;

public class ShowDbContext : DbContext
{
    public ShowDbContext(DbContextOptions<ShowDbContext> options) : base(options)
    {
    }

    public DbSet<Movie> Movies => Set<Movie>();
    public DbSet<Show> Shows => Set<Show>();
    public DbSet<ShowSeat> ShowSeats => Set<ShowSeat>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        var utcConverter = new ValueConverter<DateTime, DateTime>(
            v => v.Kind == DateTimeKind.Utc ? v : v.ToUniversalTime(),
            v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

        var nullableUtcConverter = new ValueConverter<DateTime?, DateTime?>(
            v => v.HasValue ? (v.Value.Kind == DateTimeKind.Utc ? v.Value : v.Value.ToUniversalTime()) : v,
            v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);

        modelBuilder.Entity<Movie>(entity =>
        {
            entity.HasKey(m => m.Id);

            entity.Property(m => m.Title)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(m => m.Description)
                .IsRequired()
                .HasMaxLength(1000);

            entity.Property(m => m.DurationMinutes)
                .IsRequired();

            entity.HasMany(m => m.Shows)
                .WithOne(s => s.Movie)
                .HasForeignKey(s => s.MovieId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Show>(entity =>
        {
            entity.HasKey(s => s.Id);

            entity.Property(s => s.StartTime)
                .IsRequired()
                .HasConversion(utcConverter);

            entity.Property(s => s.TheaterName)
                .IsRequired()
                .HasMaxLength(150);

            entity.HasIndex(s => s.StartTime);

            entity.HasMany(s => s.Seats)
                .WithOne(seat => seat.Show)
                .HasForeignKey(seat => seat.ShowId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ShowSeat>(entity =>
        {
            entity.HasKey(s => s.Id);

            entity.Property(s => s.SeatNumber)
                .IsRequired()
                .HasMaxLength(10);

            entity.Property(s => s.Price)
                .HasPrecision(10, 2)
                .IsRequired();

            entity.Property(s => s.Category)
                .HasConversion<int>()
                .HasDefaultValue(SeatCategory.Regular);

            entity.Property(s => s.Status)
                .HasConversion<int>()
                .HasDefaultValue(SeatStatus.Available);

            entity.Property(s => s.HoldExpiresAt)
                .HasConversion(nullableUtcConverter);

            entity.HasIndex(s => new { s.ShowId, s.SeatNumber })
                .IsUnique()
                .HasDatabaseName("UX_ShowSeats_ShowId_SeatNumber");

            entity.HasIndex(s => new { s.Status, s.HoldExpiresAt })
                .HasDatabaseName("IX_ShowSeats_Status_HoldExpiresAt");
        });

        SeedData.Seed(modelBuilder);
    }
}
