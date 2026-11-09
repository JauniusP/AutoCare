using AutoCare.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AutoCare.Data;

public class AutoCareDbContext : IdentityDbContext<ApplicationUser>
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

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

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

        modelBuilder.Entity<Car>()
            .HasOne(car => car.User)
            .WithMany()
            .HasForeignKey(car => car.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<RefreshToken>()
    .HasIndex(token => token.TokenHash)
    .IsUnique();

        modelBuilder.Entity<RefreshToken>()
            .HasOne(token => token.User)
            .WithMany()
            .HasForeignKey(token => token.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}