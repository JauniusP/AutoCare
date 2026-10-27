using System.ComponentModel.DataAnnotations;

namespace AutoCare.DTOs;

/// <summary>Duomenys paslaugai sukurti arba atnaujinti.</summary>
public class ServiceWriteDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Priežiūros įrašo ID turi būti teigiamas.")]
    public int MaintenanceRecordId { get; set; }

    [Required(ErrorMessage = "Paslaugos pavadinimas yra privalomas.")]
    [StringLength(100, ErrorMessage = "Pavadinimas negali viršyti 100 simbolių.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Aprašymas negali viršyti 500 simbolių.")]
    public string? Description { get; set; }

    [Range(typeof(decimal), "0", "1000000", ErrorMessage = "Kaina turi būti nuo 0 iki 1 000 000.")]
    public decimal Price { get; set; }
}
