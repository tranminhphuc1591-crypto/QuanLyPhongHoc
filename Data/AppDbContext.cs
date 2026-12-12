using Microsoft.EntityFrameworkCore;
using QuanLyPhongHoc.Models;

namespace QuanLyPhongHoc.Data;

/// <summary>
/// Ngữ cảnh cơ sở dữ liệu EF Core kết nối tới SQL Server LocalDB.
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<AdminAccount> AdminAccounts => Set<AdminAccount>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Equipment> Equipments => Set<Equipment>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<IncidentReport> IncidentReports => Set<IncidentReport>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<AdminAccount>(entity =>
        {
            entity.HasIndex(a => a.Username).IsUnique();
        });

        modelBuilder.Entity<Room>(entity =>
        {
            entity.HasIndex(r => r.RoomCode).IsUnique();
        });

        modelBuilder.Entity<Equipment>(entity =>
        {
            entity.HasOne(e => e.Room)
                .WithMany(r => r.Equipments)
                .HasForeignKey(e => e.RoomId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Booking>(entity =>
        {
            entity.HasIndex(b => b.BookingCode).IsUnique();
            entity.HasIndex(b => new { b.RoomId, b.BookingDate, b.Status });

            entity.HasOne(b => b.Room)
                .WithMany(r => r.Bookings)
                .HasForeignKey(b => b.RoomId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(b => b.RowVersion)
                .IsRowVersion();
        });

        modelBuilder.Entity<IncidentReport>(entity =>
        {
            entity.HasOne(i => i.Room)
                .WithMany(r => r.IncidentReports)
                .HasForeignKey(i => i.RoomId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
