using System.ComponentModel.DataAnnotations;

namespace AutoCare.Models;

public class Car
{
    public string? UserId { get; set; }

    public ApplicationUser? User { get; set; }

    public int Id { get; set; }

    [Required]
    [StringLength(60)]
    public string Make { get; set; } = string.Empty;

    [Required]
    [StringLength(60)]
    public string Model { get; set; } = string.Empty;

    [Range(1886, 2100)]
    public int Year { get; set; }

    [Required]
    [StringLength(16)]
    public string LicensePlate { get; set; } = string.Empty;

    [StringLength(17)]
    public string? Vin { get; set; }

    [Range(0, int.MaxValue)]
    public int Mileage { get; set; }

    public ICollection<MaintenanceRecord> MaintenanceRecords
    { get; set; } = new List<MaintenanceRecord>();
}