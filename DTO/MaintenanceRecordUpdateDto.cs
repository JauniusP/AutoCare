using System.ComponentModel.DataAnnotations;

namespace AutoCare.DTOs;

/// <summary>Duomenys esamam priežiūros įrašui atnaujinti.</summary>
public class MaintenanceRecordUpdateDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Automobilio ID turi būti teigiamas.")]
    public int CarId { get; set; }

    [Required(ErrorMessage = "Priežiūros data yra privaloma.")]
    public DateOnly Date { get; set; }

    [Range(0, 2_000_000,
        ErrorMessage = "Rida turi būti nuo 0 iki 2 000 000 km.")]
    public int Mileage { get; set; }

    [Required(ErrorMessage = "Aprašymas yra privalomas.")]
    [StringLength(1000, ErrorMessage = "Aprašymas negali viršyti 1000 simbolių.")]
    public string Description { get; set; } = string.Empty;
}
