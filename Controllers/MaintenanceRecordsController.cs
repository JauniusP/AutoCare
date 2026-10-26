
using AutoCare.Data;
using AutoCare.Models;
using Microsoft.AspNetCore.Mvc;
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

        if (minMileage < 0 || maxMileage < 0 ||
            (minMileage.HasValue && maxMileage.HasValue &&
             minMileage.Value > maxMileage.Value))
        {
            return BadRequest(new
            {
                message = "Ridos filtrai negali būti neigiami, o minMileage negali viršyti maxMileage."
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
            var startDateUtc = DateTime.SpecifyKind(
                fromDate.Value.Date,
                DateTimeKind.Utc);

            query = query.Where(r => r.Date >= startDateUtc);
        }

        if (toDate.HasValue)
        {
            var endDateUtc = DateTime.SpecifyKind(
                toDate.Value.Date.AddDays(1),
                DateTimeKind.Utc);

            query = query.Where(r => r.Date < endDateUtc);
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
            .ToListAsync();

        return Ok(new
        {
            carId,
            page,
            pageSize,
            totalCount,
            totalPages = (int)Math.Ceiling(totalCount / (double)pageSize),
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
            .FirstOrDefaultAsync(r => r.Id == id);

        if (record is null)
            return NotFound();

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
        CreateMaintenanceRecord(int carId, MaintenanceRecord record)
    {
        var carExists = await _context.Cars
            .AnyAsync(c => c.Id == carId);

        if (!carExists)
            return NotFound("Automobilis nerastas.");

        if (record.CarId != 0 && record.CarId != carId)
            return BadRequest("CarId nesutampa su URL nurodytu automobilio ID.");

        record.Id = 0;
        record.CarId = carId;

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
        int id, MaintenanceRecord updatedRecord)
    {
        if (id != updatedRecord.Id)
            return BadRequest("ID URL adrese turi sutapti su ID JSON objekte.");

        var record = await _context.MaintenanceRecords.FindAsync(id);

        if (record is null)
            return NotFound();

        var carExists = await _context.Cars
            .AnyAsync(c => c.Id == updatedRecord.CarId);

        if (!carExists)
            return BadRequest("Nurodytas automobilis neegzistuoja.");

        record.CarId = updatedRecord.CarId;
        record.Date = updatedRecord.Date;
        record.Mileage = updatedRecord.Mileage;
        record.Description = updatedRecord.Description;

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

        if (record is null)
            return NotFound();

        _context.MaintenanceRecords.Remove(record);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
