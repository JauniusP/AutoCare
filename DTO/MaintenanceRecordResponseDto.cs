
namespace AutoCare.DTOs;

public class MaintenanceRecordResponseDto
{
    public int Id { get; set; }
    public int CarId { get; set; }
    public DateTime Date { get; set; }
    public int Mileage { get; set; }
    public string Description { get; set; } = string.Empty;

    public List<ServiceResponseDto> Services { get; set; } = new();
}

public class MaintenanceRecordSummaryDto
{
    public int Id { get; set; }
    public int CarId { get; set; }
    public DateTime Date { get; set; }
    public int Mileage { get; set; }
    public string Description { get; set; } = string.Empty;
}
