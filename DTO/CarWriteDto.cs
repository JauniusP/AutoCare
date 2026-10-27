using System.ComponentModel.DataAnnotations;

namespace AutoCare.DTOs;

/// <summary>Duomenys, reikalingi automobiliui sukurti arba atnaujinti.</summary>
public class CarWriteDto
{
    [Required(ErrorMessage = "Automobilio markė yra privaloma.")]
    [StringLength(60, ErrorMessage = "Markė negali viršyti 60 simbolių.")]
    public string Make { get; set; } = string.Empty;

    [Required(ErrorMessage = "Automobilio modelis yra privalomas.")]
    [StringLength(60, ErrorMessage = "Modelis negali viršyti 60 simbolių.")]
    public string Model { get; set; } = string.Empty;

    [Range(1886, 2100, ErrorMessage = "Pagaminimo metai turi būti nuo 1886 iki 2100.")]
    public int Year { get; set; }

    [Required(ErrorMessage = "Valstybinis numeris yra privalomas.")]
    [StringLength(16, ErrorMessage = "Valstybinis numeris negali viršyti 16 simbolių.")]
    public string LicensePlate { get; set; } = string.Empty;

    [StringLength(17, ErrorMessage = "VIN negali viršyti 17 simbolių.")]
    public string? Vin { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "Rida negali būti neigiama.")]
    public int Mileage { get; set; }
}
