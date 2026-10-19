using AutoCare.Models;
using Microsoft.EntityFrameworkCore;

namespace AutoCare.Data;

public class AutoCareDbContext : DbContext
{
    public AutoCareDbContext(
        DbContextOptions<AutoCareDbContext> options)
        : base(options)
    {
    }

    public DbSet<Car> Cars => Set<Car>();

    public DbSet<MaintenanceRecord> MaintenanceRecords
        => Set<MaintenanceRecord>();

    public DbSet<Service> Services => Set<Service>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Car>()
            .HasIndex(car => car.LicensePlate)
            .IsUnique();

        modelBuilder.Entity<Car>()
            .HasMany(car => car.MaintenanceRecords)
            .WithOne(record => record.Car)
            .HasForeignKey(record => record.CarId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<MaintenanceRecord>()
            .HasMany(record => record.Services)
            .WithOne(service => service.MaintenanceRecord)
            .HasForeignKey(service => service.MaintenanceRecordId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Service>()
            .Property(service => service.Price)
            .HasPrecision(10, 2);
    }
}