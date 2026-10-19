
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
    /// Grąžina visų registruotų automobilių sąrašą.
    /// </summary>
    /// <returns>Automobilių sąrašas.</returns>
    /// <response code="200">Automobilių sąrašas grąžintas sėkmingai.</response>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<Car>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<Car>>> GetCars()
    {
        var cars = await _context.Cars
            .AsNoTracking()
            .ToListAsync();

        return Ok(cars);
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

        return CreatedAtAction(
            nameof(GetCar),
            new { id = car.Id },
            car);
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
