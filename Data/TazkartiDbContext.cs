using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Tazkarti.Api.Models;

namespace Tazkarti.Api.Data;

public class TazkartiDbContext : IdentityDbContext<AppUser, IdentityRole, string>
{
    public TazkartiDbContext(DbContextOptions<TazkartiDbContext> options)
        : base(options)
    {
    }

    public DbSet<Event> Events => Set<Event>();
    public DbSet<Seat> Seats => Set<Seat>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<BookingSeat> BookingSeats => Set<BookingSeat>();
    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Event>()
            .Property(e => e.TicketPrice)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Seat>()
            .HasOne<Event>()
            .WithMany()
            .HasForeignKey(s => s.EventId);

        modelBuilder.Entity<Seat>()
            .Property(s => s.RowLabel)
            .HasMaxLength(10);

        modelBuilder.Entity<Seat>()
            .HasIndex(s => new { s.EventId, s.RowLabel, s.SeatNumber })
            .IsUnique();

        modelBuilder.Entity<Booking>()
            .HasOne(b => b.User)
            .WithMany()
            .HasForeignKey(b => b.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Booking>()
            .HasOne(b => b.Event)
            .WithMany()
            .HasForeignKey(b => b.EventId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Booking>()
            .Property(b => b.Status)
            .HasConversion<string>()
            .HasMaxLength(32);

        modelBuilder.Entity<Booking>()
            .Property(b => b.UnitPrice)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Booking>()
            .HasIndex(b => new { b.UserId, b.CreatedAt });

        modelBuilder.Entity<BookingSeat>()
            .HasOne(bs => bs.Booking)
            .WithMany(b => b.Seats)
            .HasForeignKey(bs => bs.BookingId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<BookingSeat>()
            .HasOne(bs => bs.Seat)
            .WithMany(s => s.BookingSeats)
            .HasForeignKey(bs => bs.SeatId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<BookingSeat>()
            .HasIndex(bs => new { bs.BookingId, bs.SeatId })
            .IsUnique();

        // Event times are stored in UTC. SQL Server's datetime2 doesn't keep that, so mark values
        // as UTC when they are read; the API then sends them with a "Z" and browsers show local time.
        modelBuilder.Entity<Event>()
            .Property(eventItem => eventItem.EventDate)
            .HasConversion(
                value => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc),
                value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

        modelBuilder.Entity<Payment>()
            .HasOne(payment => payment.Booking)
            .WithOne(booking => booking.Payment)
            .HasForeignKey<Payment>(payment => payment.BookingId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Payment>()
            .HasIndex(payment => payment.BookingId)
            .IsUnique();

        modelBuilder.Entity<Payment>()
            .HasIndex(payment => payment.TransactionReference)
            .IsUnique();

        modelBuilder.Entity<Payment>()
            .Property(payment => payment.Amount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Payment>()
            .Property(payment => payment.Method)
            .HasConversion<string>()
            .HasMaxLength(32);

        modelBuilder.Entity<Payment>()
            .Property(payment => payment.Status)
            .HasConversion<string>()
            .HasMaxLength(32);

        modelBuilder.Entity<Payment>()
            .Property(payment => payment.CardLast4)
            .HasMaxLength(4);

        modelBuilder.Entity<Payment>()
            .Property(payment => payment.TransactionReference)
            .HasMaxLength(40);
    }
}