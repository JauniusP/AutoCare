using System.ComponentModel.DataAnnotations;

namespace AutoCare.DTOs;

public class MaintenanceRecordCreateDto : IValidatableObject
{
    [Required]
    public DateTime? Date { get; set; }

    [Range(0, 2_000_000,
        ErrorMessage = "Rida turi būti nuo 0 iki 2 000 000 km.")]
    public int Mileage { get; set; }

    [Required]
    [StringLength(1000)]
    public string Description { get; set; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (Date.HasValue)
        {
            var date = Date.Value.Date;

            if (date < new DateTime(1900, 1, 1))
            {
                yield return new ValidationResult(
                    "Data negali būti ankstesnė nei 1900-01-01.",
                    new[] { nameof(Date) });
            }

            if (date > DateTime.Today.AddDays(1))
            {
                yield return new ValidationResult(
                    "Techninės priežiūros data negali būti tolimoje ateityje.",
                    new[] { nameof(Date) });
            }
        }
    }
}