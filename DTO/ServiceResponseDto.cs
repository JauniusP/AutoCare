
namespace AutoCare.DTOs;

public class ServiceResponseDto
{
    public int Id { get; set; }
    public int MaintenanceRecordId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }

    public MaintenanceRecordSummaryDto? MaintenanceRecord { get; set; }
}
