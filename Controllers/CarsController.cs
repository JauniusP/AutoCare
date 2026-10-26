
using AutoCare.Data;
using AutoCare.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutoCare.Controllers;

[ApiController]
[Route("api/cars")]
public class CarsController : ControllerBase
{
    private readonly AutoCareDbContext _context;

    public CarsController(AutoCareDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Grąžina automobilių sąrašą su puslapiavimu ir filtravimu.
    /// </summary>
    /// <param name="page">Puslapio numeris, pradedant nuo 1.</param>
    /// <param name="pageSize">Įrašų skaičius puslapyje (1–100).</param>
    /// <param name="make">Pasirenkamas gamintojo filtras.</param>
    /// <param name="model">Pasirenkamas modelio filtras.</param>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<object>> GetCars(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? make = null,
        [FromQuery] string? model = null)
    {
        if (page < 1 || pageSize < 1 || pageSize > 100)
        {
            return BadRequest(new
            {
                message = "page turi būti bent 1, o pageSize turi būti nuo 1 iki 100."
            });
        }

        var query = _context.Cars.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(make))
        {
            query = query.Where(car =>
                car.Make.ToLower().Contains(make.Trim().ToLower()));
        }

        if (!string.IsNullOrWhiteSpace(model))
        {
            query = query.Where(car =>
                car.Model.ToLower().Contains(model.Trim().ToLower()));
        }

        var totalCount = await query.CountAsync();

        var cars = await query
            .OrderBy(car => car.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return Ok(new
        {
            page,
            pageSize,
            totalCount,
            totalPages = (int)Math.Ceiling(totalCount / (double)pageSize),
            items = cars
        });
    }

    /// <summary>
    /// Grąžina vieną automobilį pagal jo ID.
    /// </summary>
    /// <param name="id">Automobilio identifikatorius.</param>
    /// <response code="200">Automobilis rastas.</response>
    /// <response code="404">Automobilis nerastas.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(Car), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Car>> GetCar(int id)
    {
        var car = await _context.Cars
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id);

        if (car is null)
            return NotFound();

        return Ok(car);
    }


    /// <summary>
    /// Grąžina automobilį kartu su jo priežiūros įrašais ir atliktomis paslaugomis.
    /// Atsakyme pateikiamos ir susijusių resursų hipermedijos nuorodos.
    /// </summary>
    /// <param name="id">Automobilio identifikatorius.</param>
    /// <response code="200">Automobilio istorija grąžinta sėkmingai.</response>
    /// <response code="404">Automobilis nerastas.</response>
    [HttpGet("{id:int}/history")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<object>> GetCarHistory(int id)
    {
        var car = await _context.Cars
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new
            {
                c.Id,
                c.Make,
                c.Model,
                c.Year,
                c.LicensePlate,
                c.Vin,
                c.Mileage
            })
            .FirstOrDefaultAsync();

        if (car is null)
            return NotFound("Automobilis nerastas.");

        var records = await _context.MaintenanceRecords
            .AsNoTracking()
            .Where(r => r.CarId == id)
            .OrderByDescending(r => r.Date)
            .Select(r => new
            {
                r.Id,
                r.CarId,
                r.Date,
                r.Mileage,
                r.Description,
                Services = _context.Services
                    .AsNoTracking()
                    .Where(s => s.MaintenanceRecordId == r.Id)
                    .OrderBy(s => s.Id)
                    .Select(s => new
                    {
                        s.Id,
                        s.MaintenanceRecordId,
                        s.Name,
                        s.Description,
                        s.Price
                    })
                    .ToList(),
                Links = new
                {
                    Self = $"/api/maintenance-records/{r.Id}",
                    Services = $"/api/cars/{id}/maintenance-records/{r.Id}/services"
                }
            })
            .ToListAsync();

        return Ok(new
        {
            Data = new
            {
                Car = car,
                MaintenanceRecords = records
            },
            Links = new
            {
                Self = $"/api/cars/{id}",
                History = $"/api/cars/{id}/history",
                MaintenanceRecords = $"/api/cars/{id}/maintenance-records"
            }
        });
    }



    /// <summary>
    /// Sukuria naują automobilį.
    /// </summary>
    /// <param name="car">Kuriamo automobilio duomenys.</param>
    /// <response code="201">Automobilis sukurtas.</response>
    /// <response code="400">Pateikti netinkami duomenys.</response>
    [HttpPost]
    [ProducesResponseType(typeof(Car), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Car>> CreateCar(Car car)
    {
        _context.Cars.Add(car);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetCar), new { id = car.Id }, car);
    }

    /// <summary>
    /// Atnaujina esamo automobilio duomenis.
    /// </summary>
    /// <param name="id">Atnaujinamo automobilio ID.</param>
    /// <param name="updatedCar">Nauji automobilio duomenys.</param>
    /// <response code="204">Automobilis atnaujintas.</response>
    /// <response code="400">URL ir JSON ID nesutampa arba duomenys netinkami.</response>
    /// <response code="404">Automobilis nerastas.</response>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateCar(int id, Car updatedCar)
    {
        if (id != updatedCar.Id)
            return BadRequest("ID URL adrese turi sutapti su ID JSON objekte.");

        var car = await _context.Cars.FindAsync(id);

        if (car is null)
            return NotFound();

        car.Make = updatedCar.Make;
        car.Model = updatedCar.Model;
        car.Year = updatedCar.Year;
        car.LicensePlate = updatedCar.LicensePlate;
        car.Vin = updatedCar.Vin;
        car.Mileage = updatedCar.Mileage;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// Ištrina automobilį pagal jo ID.
    /// </summary>
    /// <param name="id">Ištrinamo automobilio ID.</param>
    /// <response code="204">Automobilis ištrintas.</response>
    /// <response code="404">Automobilis nerastas.</response>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteCar(int id)
    {
        var car = await _context.Cars.FindAsync(id);

        if (car is null)
            return NotFound();

        _context.Cars.Remove(car);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
