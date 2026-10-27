
namespace AutoCare.DTOs;

public class CarResponseDto
{
    public int Id { get; set; }
    public string Make { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int Year { get; set; }
    public string LicensePlate { get; set; } = string.Empty;
    public string? Vin { get; set; }
    public int Mileage { get; set; }

    public List<MaintenanceRecordResponseDto> MaintenanceRecords
    { get; set; } = new();
}
