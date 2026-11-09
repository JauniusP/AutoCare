
using AutoCare.Data;
using AutoCare.Models;
using Microsoft.AspNetCore.Mvc;
using AutoCare.DTOs;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;

namespace AutoCare.Controllers;

[ApiController]
[Route("api/cars")]
[Authorize]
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
            return BadRequest(
                "page turi būti bent 1, o pageSize turi būti nuo 1 iki 100.");
        }

        var query = GetAccessibleCars()
    .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(make))
        {
            var searchMake = make.Trim().ToLower();
            query = query.Where(c =>
                c.Make.ToLower().Contains(searchMake));
        }

        if (!string.IsNullOrWhiteSpace(model))
        {
            var searchModel = model.Trim().ToLower();
            query = query.Where(c =>
                c.Model.ToLower().Contains(searchModel));
        }

        var totalCount = await query.CountAsync();

        var cars = await query
            .OrderBy(c => c.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new CarResponseDto
            {
                Id = c.Id,
                Make = c.Make,
                Model = c.Model,
                Year = c.Year,
                LicensePlate = c.LicensePlate,
                Vin = c.Vin,
                Mileage = c.Mileage,
                MaintenanceRecords = c.MaintenanceRecords
                    .OrderByDescending(r => r.Date)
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
                    .ToList()
            })
            .ToListAsync();

        return Ok(new
        {
            page,
            pageSize,
            totalCount,
            totalPages = (int)Math.Ceiling(
                totalCount / (double)pageSize),
            filters = new { make, model },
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
    public async Task<ActionResult<CarResponseDto>> GetCar(int id)
    {
        var car = await GetAccessibleCars()
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CarResponseDto
            {
                Id = c.Id,
                Make = c.Make,
                Model = c.Model,
                Year = c.Year,
                LicensePlate = c.LicensePlate,
                Vin = c.Vin,
                Mileage = c.Mileage,
                MaintenanceRecords = c.MaintenanceRecords
                    .OrderByDescending(r => r.Date)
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
                    .ToList()
            })
            .FirstOrDefaultAsync();

        if (car == null)
        {
            return NotFound($"Automobilis su ID {id} nerastas.");
        }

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
        var car = await GetAccessibleCars()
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

        if (car == null)
        {
            return NotFound(new
            {
                message = $"Automobilis su ID {id} nerastas."
            });
        }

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
    [Authorize(Roles = "Admin,User")]
    [ProducesResponseType(typeof(CarResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CarResponseDto>> CreateCar(CarWriteDto dto)
    {
        var userId = GetCurrentUserId();

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        bool exists = await _context.Cars
            .AnyAsync(c => c.LicensePlate == dto.LicensePlate);

        if (exists)
        {
            return BadRequest(new
            {
                message = "Automobilis su tokiu valstybiniu numeriu jau egzistuoja."
            });
        }

        var car = new Car
        {
            Make = dto.Make,
            Model = dto.Model,
            Year = dto.Year,
            LicensePlate = dto.LicensePlate,
            Vin = dto.Vin,
            Mileage = dto.Mileage,

            // Savininkas nustatomas pagal prisijungusį naudotoją.
            UserId = userId
        };

        _context.Cars.Add(car);

        await _context.SaveChangesAsync();

        var response = new CarResponseDto
        {
            Id = car.Id,
            Make = car.Make,
            Model = car.Model,
            Year = car.Year,
            LicensePlate = car.LicensePlate,
            Vin = car.Vin,
            Mileage = car.Mileage
        };

        return CreatedAtAction(
            nameof(GetCar),
            new { id = car.Id },
            response);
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
    [Authorize(Roles = "Admin,User")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateCar(
    int id,
    CarWriteDto dto)
    {
        var query = _context.Cars.AsQueryable();

        // Administratorius gali redaguoti visus automobilius.
        // Paprastas naudotojas – tik savo.
        if (!User.IsInRole("Admin"))
        {
            var userId = GetCurrentUserId();

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized();
            }

            query = query.Where(c => c.UserId == userId);
        }

        var car = await query.FirstOrDefaultAsync(c => c.Id == id);

        if (car == null)
        {
            return NotFound(new
            {
                message = $"Automobilis su ID {id} nerastas."
            });
        }

        bool duplicatePlate = await _context.Cars
            .AnyAsync(c => c.Id != id &&
                           c.LicensePlate == dto.LicensePlate);

        if (duplicatePlate)
        {
            return BadRequest(new
            {
                message = "Automobilis su tokiu valstybiniu numeriu jau egzistuoja."
            });
        }

        car.Make = dto.Make;
        car.Model = dto.Model;
        car.Year = dto.Year;
        car.LicensePlate = dto.LicensePlate;
        car.Vin = dto.Vin;
        car.Mileage = dto.Mileage;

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
    [Authorize(Roles = "Admin,User")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteCar(int id)
    {
        var query = _context.Cars.AsQueryable();

        // Administratorius gali ištrinti visus automobilius.
        // Paprastas naudotojas – tik savo.
        if (!User.IsInRole("Admin"))
        {
            var userId = GetCurrentUserId();

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized();
            }

            query = query.Where(c => c.UserId == userId);
        }

        var car = await query.FirstOrDefaultAsync(c => c.Id == id);

        if (car == null)
        {
            return NotFound(new
            {
                message = $"Automobilis su ID {id} nerastas."
            });
        }

        _context.Cars.Remove(car);

        await _context.SaveChangesAsync();

        return NoContent();
    }

    private string? GetCurrentUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
    }

    private IQueryable<Car> GetAccessibleCars()
    {
        var query = _context.Cars.AsQueryable();

        // Administratorius ir mechanikas mato visus automobilius.
        if (User.IsInRole("Admin") || User.IsInRole("Mechanic"))
        {
            return query;
        }

        // Paprastas naudotojas mato tik savo automobilius.
        var userId = GetCurrentUserId();

        if (string.IsNullOrWhiteSpace(userId))
        {
            return query.Where(car => false);
        }

        return query.Where(car => car.UserId == userId);
    }
}
