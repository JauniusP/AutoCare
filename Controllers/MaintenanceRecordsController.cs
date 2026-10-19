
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
    /// Grąžina konkretaus automobilio techninės priežiūros ir remonto įrašus.
    /// </summary>
    /// <param name="carId">Automobilio identifikatorius.</param>
    /// <response code="200">Įrašų sąrašas grąžintas sėkmingai.</response>
    /// <response code="404">Automobilis nerastas.</response>
    [HttpGet("/api/cars/{carId:int}/maintenance-records")]
    [ProducesResponseType(
    typeof(IEnumerable<MaintenanceRecord>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IEnumerable<MaintenanceRecord>>>
        GetCarMaintenanceRecords(int carId)
    {
        var carExists = await _context.Cars
            .AnyAsync(c => c.Id == carId);

        if (!carExists)
            return NotFound("Automobilis nerastas.");

        var records = await _context.MaintenanceRecords
            .AsNoTracking()
            .Where(r => r.CarId == carId)
            .OrderByDescending(r => r.Date)
            .ToListAsync();

        return Ok(records);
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
