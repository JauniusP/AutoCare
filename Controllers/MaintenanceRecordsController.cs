
using AutoCare.Data;
using AutoCare.Models;
using Microsoft.AspNetCore.Mvc;
using AutoCare.DTOs;
using Microsoft.EntityFrameworkCore;

namespace AutoCare.Controllers;

[ApiController]
[Route("api/maintenance-records")]
public class MaintenanceRecordsController : ControllerBase
{
    private readonly AutoCareDbContext _context;

    public MaintenanceRecordsController(AutoCareDbContext context)
    {
        _context = context;
    }


    /// <summary>
    /// Grąžina konkretaus automobilio priežiūros ir remonto įrašus
    /// su puslapiavimu ir filtravimu.
    /// </summary>
    /// <param name="carId">Automobilio identifikatorius.</param>
    /// <param name="page">Puslapio numeris, pradedant nuo 1.</param>
    /// <param name="pageSize">Įrašų skaičius puslapyje (1–100).</param>
    /// <param name="fromDate">Neprivaloma pradžios data.</param>
    /// <param name="toDate">Neprivaloma pabaigos data.</param>
    /// <param name="minMileage">Minimali automobilio rida.</param>
    /// <param name="maxMileage">Maksimali automobilio rida.</param>
    /// <response code="200">Įrašų sąrašas grąžintas sėkmingai.</response>
    /// <response code="400">Neteisingi puslapiavimo arba filtro parametrai.</response>
    /// <response code="404">Automobilis nerastas.</response>
    [HttpGet("/api/cars/{carId:int}/maintenance-records")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<object>> GetCarMaintenanceRecords(
        int carId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] int? minMileage = null,
        [FromQuery] int? maxMileage = null)
    {
        if (page < 1 || pageSize < 1 || pageSize > 100)
        {
            return BadRequest(new
            {
                message = "page turi būti bent 1, o pageSize turi būti nuo 1 iki 100."
            });
        }

        if (fromDate.HasValue && toDate.HasValue &&
            fromDate.Value.Date > toDate.Value.Date)
        {
            return BadRequest(new
            {
                message = "fromDate negali būti vėlesnė už toDate."
            });
        }

        if (minMileage < 0)
        {
            return BadRequest(new
            {
                message = "Parametras „minMileage“ negali būti neigiamas.",
            });
        }

        if (maxMileage < 0)
        {
            return BadRequest(new
            {
                message = "Parametras „maxMileage“ negali būti neigiamas.",
            });
        }

        if (minMileage.HasValue &&
            maxMileage.HasValue &&
            minMileage.Value > maxMileage.Value)
        {
            return BadRequest(new
            {
                message = "Minimali rida negali būti didesnė už maksimalią ridą.",
            });
        }

        var carExists = await _context.Cars
            .AnyAsync(c => c.Id == carId);

        if (!carExists)
            return NotFound("Automobilis nerastas.");

        var query = _context.MaintenanceRecords
            .AsNoTracking()
            .Where(r => r.CarId == carId);


        if (fromDate.HasValue)
        {
            var startDate = DateTime.SpecifyKind(
                fromDate.Value,
                DateTimeKind.Utc);

            query = query.Where(x => x.Date >= startDate);
        }

        if (toDate.HasValue)
        {
            var endDate = DateTime.SpecifyKind(
                toDate.Value.Date,
                DateTimeKind.Utc);

            if (endDate < DateTime.MaxValue.Date)
            {
                var exclusiveEndDate = endDate.AddDays(1);
                query = query.Where(x => x.Date < exclusiveEndDate);
            }
            else
            {
                query = query.Where(x => x.Date <= DateTime.MaxValue);
            }
        }


        if (minMileage.HasValue)
            query = query.Where(r => r.Mileage >= minMileage.Value);

        if (maxMileage.HasValue)
            query = query.Where(r => r.Mileage <= maxMileage.Value);

        var totalCount = await query.CountAsync();

        var records = await query
            .OrderByDescending(r => r.Date)
            .ThenByDescending(r => r.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new MaintenanceRecordResponseDto
            {
                Id = r.Id,
                CarId = r.CarId,
                Date = r.Date,
                Mileage = r.Mileage,
                Description = r.Description,
                Services = r.Services
                    .Select(s => new ServiceResponseDto
                    {
                        Id = s.Id,
                        MaintenanceRecordId = s.MaintenanceRecordId,
                        Name = s.Name,
                        Description = s.Description,
                        Price = s.Price
                    })
                    .ToList()
            })
            .ToListAsync();

        return Ok(new
        {
            carId,
            page,
            pageSize,
            totalCount,
            totalPages = (int)Math.Ceiling(
                totalCount / (double)pageSize),
            filters = new
            {
                fromDate,
                toDate,
                minMileage,
                maxMileage
            },
            items = records
        });
    }

    /// <summary>
    /// Grąžina konkretaus automobilio konkretaus priežiūros įrašo paslaugas.
    /// </summary>
    /// <param name="carId">Automobilio identifikatorius.</param>
    /// <param name="recordId">Techninės priežiūros įrašo identifikatorius.</param>
    /// <response code="200">Paslaugos grąžintos sėkmingai.</response>
    /// <response code="404">Automobilis arba jam priklausantis įrašas nerastas.</response>
    [HttpGet("/api/cars/{carId:int}/maintenance-records/{recordId:int}/services")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IEnumerable<Service>>> GetRecordServices(
        int carId,
        int recordId)
    {
        var recordExists = await _context.MaintenanceRecords
            .AnyAsync(r => r.Id == recordId && r.CarId == carId);

        if (!recordExists)
        {
            return NotFound(
                "Techninės priežiūros įrašas nerastas arba nepriklauso nurodytam automobiliui.");
        }

        var services = await _context.Services
            .AsNoTracking()
            .Where(s => s.MaintenanceRecordId == recordId)
            .OrderBy(s => s.Id)
            .ToListAsync();

        return Ok(services);
    }


    /// <summary>
    /// Grąžina vieną techninės priežiūros įrašą pagal ID.
    /// </summary>
    /// <param name="id">Įrašo identifikatorius.</param>
    /// <response code="200">Įrašas rastas.</response>
    /// <response code="404">Įrašas nerastas.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType(
    typeof(MaintenanceRecord), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MaintenanceRecord>> GetMaintenanceRecord(
        int id)
    {

        var record = await _context.MaintenanceRecords
            .AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => new MaintenanceRecordResponseDto
            {
                Id = r.Id,
                CarId = r.CarId,
                Date = r.Date,
                Mileage = r.Mileage,
                Description = r.Description,
                Services = r.Services
                    .Select(s => new ServiceResponseDto
                    {
                        Id = s.Id,
                        MaintenanceRecordId = s.MaintenanceRecordId,
                        Name = s.Name,
                        Description = s.Description,
                        Price = s.Price
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync();

        if (record == null)
        {
            return NotFound(
                $"Priežiūros įrašas su ID {id} nerastas.");
        }

        return Ok(record);

    }

    /// <summary>
    /// Sukuria naują techninės priežiūros įrašą nurodytam automobiliui.
    /// </summary>
    /// <param name="carId">Automobilio identifikatorius.</param>
    /// <param name="record">Kuriamo įrašo duomenys.</param>
    /// <response code="201">Įrašas sukurtas.</response>
    /// <response code="400">Pateikti netinkami duomenys.</response>
    /// <response code="404">Automobilis nerastas.</response>
    [HttpPost("/api/cars/{carId:int}/maintenance-records")]
    [ProducesResponseType(
    typeof(MaintenanceRecord), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MaintenanceRecord>>
    CreateMaintenanceRecord(
        int carId,
        MaintenanceRecordCreateDto dto)
    {
        var car = await _context.Cars
            .FirstOrDefaultAsync(c => c.Id == carId);

        if (car == null)
            return NotFound("Automobilis nerastas.");

        if (!dto.Date.HasValue)
            return BadRequest("Priežiūros data yra privaloma.");

        DateTime date;

        if (dto.Date.Value.TimeOfDay == TimeSpan.Zero)
        {
            // Data pateikta be laiko – sugeneruojame atsitiktinį laiką.
            int randomMinutes = Random.Shared.Next(8 * 60, 18 * 60 + 1);

            date = dto.Date.Value.Date.AddMinutes(randomMinutes);
        }
        else
        {
            // Data ir laikas pateikti – naudojame juos.
            date = dto.Date.Value;
        }

        // Pašaliname sekundes ir milisekundes.
        date = new DateTime(
            date.Year,
            date.Month,
            date.Day,
            date.Hour,
            date.Minute,
            0,
            date.Kind);

        // Normalizuojame į UTC.
        date = date.Kind switch
        {
            DateTimeKind.Utc => date,
            DateTimeKind.Local => date.ToUniversalTime(),
            _ => DateTime.SpecifyKind(date, DateTimeKind.Utc)
        };

        var record = new MaintenanceRecord
        {
            CarId = carId,
            Date = date,
            Mileage = dto.Mileage,
            Description = dto.Description
        };

        _context.MaintenanceRecords.Add(record);
        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetMaintenanceRecord),
            new { id = record.Id },
            record);
    }

    /// <summary>
    /// Atnaujina esamą techninės priežiūros įrašą.
    /// </summary>
    /// <param name="id">Atnaujinamo įrašo ID.</param>
    /// <param name="updatedRecord">Nauji įrašo duomenys.</param>
    /// <response code="204">Įrašas atnaujintas.</response>
    /// <response code="400">ID nesutampa arba nurodytas neegzistuojantis automobilis.</response>
    /// <response code="404">Įrašas nerastas.</response>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateMaintenanceRecord(
    int id,
    MaintenanceRecordUpdateDto dto)
    {
        var record = await _context.MaintenanceRecords.FindAsync(id);

        if (record == null)
        {
            return NotFound(new
            {
                message = $"Paslauga su ID {id} nerasta."
            });
        }

        var carExists = await _context.Cars
            .AnyAsync(c => c.Id == dto.CarId);

        if (!carExists)
            return BadRequest("Nurodytas automobilis neegzistuoja.");

        record.CarId = dto.CarId;
        record.Date = dto.Date.ToDateTime(
            TimeOnly.MinValue,
            DateTimeKind.Utc);
        record.Mileage = dto.Mileage;
        record.Description = dto.Description;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// Ištrina techninės priežiūros įrašą pagal ID.
    /// </summary>
    /// <param name="id">Ištrinamo įrašo ID.</param>
    /// <response code="204">Įrašas ištrintas.</response>
    /// <response code="404">Įrašas nerastas.</response>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteMaintenanceRecord(int id)
    {
        var record = await _context.MaintenanceRecords.FindAsync(id);

        if (record == null)
        {
            return NotFound(new
            {
                message = $"Paslauga su ID {id} nerasta."
            });
        }

        _context.MaintenanceRecords.Remove(record);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
