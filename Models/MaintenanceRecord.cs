using System.ComponentModel.DataAnnotations;

namespace AutoCare.Models;

public class MaintenanceRecord
{
    public int Id { get; set; }

    [Required]
    public int CarId { get; set; }

    [Required]
    public DateTime Date { get; set; }

    [Range(0, int.MaxValue)]
    public int Mileage { get; set; }

    [Required]
    [StringLength(1000)]
    public string Description { get; set; } = string.Empty;

    public Car? Car { get; set; }

    public ICollection<Service> Services
    { get; set; } = new List<Service>();
}