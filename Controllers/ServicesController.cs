
using AutoCare.Data;
using AutoCare.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoCare.Controllers;

[ApiController]
[Route("api/services")]
public class ServicesController : ControllerBase
{
    private readonly AutoCareDbContext _context;

    public ServicesController(AutoCareDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Grąžina visų atliktų paslaugų sąrašą.
    /// </summary>
    /// <response code="200">Paslaugų sąrašas grąžintas sėkmingai.</response>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<Service>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<Service>>> GetServices()
    {
        var services = await _context.Services
            .AsNoTracking()
            .ToListAsync();

        return Ok(services);
    }

    /// <summary>
    /// Grąžina vieną atliktą paslaugą pagal ID.
    /// </summary>
    /// <param name="id">Paslaugos identifikatorius.</param>
    /// <response code="200">Paslauga rasta.</response>
    /// <response code="404">Paslauga nerasta.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(Service), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Service>> GetService(int id)
    {
        var service = await _context.Services
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id);

        if (service is null)
            return NotFound();

        return Ok(service);
    }

    /// <summary>
    /// Sukuria naują atliktos paslaugos įrašą.
    /// </summary>
    /// <param name="service">Kuriamos paslaugos duomenys.</param>
    /// <response code="201">Paslauga sukurta.</response>
    /// <response code="400">Nurodytas neegzistuojantis priežiūros įrašas arba netinkami duomenys.</response>
    [HttpPost]
    [ProducesResponseType(typeof(Service), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Service>> CreateService(Service service)
    {
        var recordExists = await _context.MaintenanceRecords
            .AnyAsync(r => r.Id == service.MaintenanceRecordId);

        if (!recordExists)
            return BadRequest("Nurodytas priežiūros įrašas neegzistuoja.");

        service.Id = 0;

        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetService),
            new { id = service.Id },
            service);
    }

    /// <summary>
    /// Atnaujina esamą atliktos paslaugos įrašą.
    /// </summary>
    /// <param name="id">Atnaujinamos paslaugos ID.</param>
    /// <param name="updatedService">Nauji paslaugos duomenys.</param>
    /// <response code="204">Paslauga atnaujinta.</response>
    /// <response code="400">ID nesutampa arba priežiūros įrašas neegzistuoja.</response>
    /// <response code="404">Paslauga nerasta.</response>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateService(int id, Service updatedService)
    {
        if (id != updatedService.Id)
            return BadRequest("ID URL adrese turi sutapti su ID JSON objekte.");

        var service = await _context.Services.FindAsync(id);

        if (service is null)
            return NotFound();

        var recordExists = await _context.MaintenanceRecords
            .AnyAsync(r => r.Id == updatedService.MaintenanceRecordId);

        if (!recordExists)
            return BadRequest("Nurodytas priežiūros įrašas neegzistuoja.");

        service.MaintenanceRecordId = updatedService.MaintenanceRecordId;
        service.Name = updatedService.Name;
        service.Description = updatedService.Description;
        service.Price = updatedService.Price;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// Ištrina atliktos paslaugos įrašą pagal ID.
    /// </summary>
    /// <param name="id">Ištrinamos paslaugos ID.</param>
    /// <response code="204">Paslauga ištrinta.</response>
    /// <response code="404">Paslauga nerasta.</response>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteService(int id)
    {
        var service = await _context.Services.FindAsync(id);

        if (service is null)
            return NotFound();

        _context.Services.Remove(service);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
