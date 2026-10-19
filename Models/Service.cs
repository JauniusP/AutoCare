using System.ComponentModel.DataAnnotations;

namespace AutoCare.Models;

public class Service
{
    public int Id { get; set; }

    [Required]
    public int MaintenanceRecordId { get; set; }

    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [Range(typeof(decimal), "0", "1000000")]
    public decimal Price { get; set; }

    public MaintenanceRecord? MaintenanceRecord { get; set; }
}