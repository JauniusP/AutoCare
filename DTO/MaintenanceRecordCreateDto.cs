using System.ComponentModel.DataAnnotations;

namespace AutoCare.DTOs;

public class MaintenanceRecordCreateDto
{
    [Required(ErrorMessage = "Priežiūros data yra privaloma.")]
    public DateTime? Date { get; set; }

    [Range(0, int.MaxValue,
        ErrorMessage = "Rida negali būti neigiama.")]
    public int Mileage { get; set; }

    [Required(ErrorMessage = "Aprašymas yra privalomas.")]
    [StringLength(1000,
        ErrorMessage = "Aprašymas negali viršyti 1000 simbolių.")]
    public string Description { get; set; } = string.Empty;
}