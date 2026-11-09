
using AutoCare.Data;
using AutoCare.Models;
using AutoCare.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;

namespace AutoCare.Controllers;

[ApiController]
[Route("api/services")]
[Authorize]
public class ServicesController : ControllerBase
{
    private readonly AutoCareDbContext _context;

    public ServicesController(AutoCareDbContext context)
    {
        _context = context;
    }


    /// <summary>
    /// Grąžina paslaugų sąrašą su puslapiavimu ir filtravimu.
    /// </summary>
    /// <param name="page">Puslapio numeris, pradedant nuo 1.</param>
    /// <param name="pageSize">Įrašų skaičius puslapyje (1–100).</param>
    /// <param name="name">Pasirenkamas paslaugos pavadinimo filtras.</param>
    /// <param name="minPrice">Minimali paslaugos kaina.</param>
    /// <param name="maxPrice">Maksimali paslaugos kaina.</param>
    /// <response code="200">Paslaugų sąrašas grąžintas sėkmingai.</response>
    /// <response code="400">Netinkami puslapiavimo arba kainos parametrai.</response>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<object>> GetServices(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? name = null,
        [FromQuery] decimal? minPrice = null,
        [FromQuery] decimal? maxPrice = null)
    {
        if (page < 1 || pageSize < 1 || pageSize > 100)
        {
            return BadRequest(new
            {
                message = "page turi būti bent 1, o pageSize turi būti nuo 1 iki 100."
            });
        }

        if (minPrice < 0 || maxPrice < 0 ||
            (minPrice.HasValue && maxPrice.HasValue &&
             minPrice.Value > maxPrice.Value))
        {
            return BadRequest(new
            {
                message = "Kainos turi būti neneigiamos, o minPrice negali viršyti maxPrice."
            });
        }

        var query = GetAccessibleServices()
    .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(name))
        {
            var searchName = name.Trim().ToLower();

            query = query.Where(s =>
                s.Name.ToLower().Contains(searchName));
        }

        if (minPrice.HasValue)
            query = query.Where(s => s.Price >= minPrice.Value);

        if (maxPrice.HasValue)
            query = query.Where(s => s.Price <= maxPrice.Value);

        var totalCount = await query.CountAsync();

        var services = await query
            .OrderBy(s => s.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(s => new ServiceResponseDto
            {
                Id = s.Id,
                MaintenanceRecordId = s.MaintenanceRecordId,
                Name = s.Name,
                Description = s.Description,
                Price = s.Price,
                MaintenanceRecord = s.MaintenanceRecord == null
                    ? null
                    : new MaintenanceRecordSummaryDto
                    {
                        Id = s.MaintenanceRecord.Id,
                        CarId = s.MaintenanceRecord.CarId,
                        Date = s.MaintenanceRecord.Date,
                        Mileage = s.MaintenanceRecord.Mileage,
                        Description = s.MaintenanceRecord.Description
                    }
            })
            .ToListAsync();

        return Ok(new
        {
            page,
            pageSize,
            totalCount,
            totalPages = (int)Math.Ceiling(
                totalCount / (double)pageSize),
            filters = new { name, minPrice, maxPrice },
            items = services
        });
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
    public async Task<ActionResult<ServiceResponseDto>> GetService(int id)
    {
        var service = await GetAccessibleServices()
            .AsNoTracking()
            .Where(s => s.Id == id)
            .Select(s => new ServiceResponseDto
            {
                Id = s.Id,
                MaintenanceRecordId = s.MaintenanceRecordId,
                Name = s.Name,
                Description = s.Description,
                Price = s.Price,
                MaintenanceRecord = s.MaintenanceRecord == null
                    ? null
                    : new MaintenanceRecordSummaryDto
                    {
                        Id = s.MaintenanceRecord.Id,
                        CarId = s.MaintenanceRecord.CarId,
                        Date = s.MaintenanceRecord.Date,
                        Mileage = s.MaintenanceRecord.Mileage,
                        Description = s.MaintenanceRecord.Description
                    }
            })
            .FirstOrDefaultAsync();

        if (service == null)
        {
            return NotFound(
                $"Paslauga su ID {id} nerasta.");
        }

        return Ok(service);
    }

    /// <summary>
    /// Sukuria naują atliktos paslaugos įrašą.
    /// </summary>
    /// <param name="service">Kuriamos paslaugos duomenys.</param>
    /// <response code="201">Paslauga sukurta.</response>
    /// <response code="400">Nurodytas neegzistuojantis priežiūros įrašas arba netinkami duomenys.</response>
    [HttpPost]
    [ProducesResponseType(typeof(ServiceResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ServiceResponseDto>> CreateService(
    ServiceWriteDto dto)
    {
        var record = await _context.MaintenanceRecords
            .Include(r => r.Car)
            .FirstOrDefaultAsync(r => r.Id == dto.MaintenanceRecordId);

        if (record == null)
        {
            return BadRequest("Nurodytas priežiūros įrašas neegzistuoja.");
        }

        if (!CanAccessCar(record.Car))
        {
            return NotFound("Techninės priežiūros įrašas nerastas.");
        }

        var service = new Service
        {
            MaintenanceRecordId = dto.MaintenanceRecordId,
            Name = dto.Name,
            Description = dto.Description,
            Price = dto.Price
        };

        _context.Services.Add(service);

        await _context.SaveChangesAsync();

        var response = new ServiceResponseDto
        {
            Id = service.Id,
            MaintenanceRecordId = service.MaintenanceRecordId,
            Name = service.Name,
            Description = service.Description,
            Price = service.Price
        };

        return CreatedAtAction(
            nameof(GetService),
            new { id = service.Id },
            response);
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
    public async Task<IActionResult> UpdateService(
    int id,
    ServiceWriteDto dto)
    {
        var service = await _context.Services
            .Include(s => s.MaintenanceRecord)
                .ThenInclude(r => r.Car)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (service == null)
        {
            return NotFound(new
            {
                message = $"Paslauga su ID {id} nerasta."
            });
        }

        // Tikriname esamos paslaugos savininką.
        if (!CanAccessCar(service.MaintenanceRecord.Car))
        {
            return NotFound("Paslauga nerasta.");
        }

        // Tikriname naują techninės priežiūros įrašą.
        var targetRecord = await _context.MaintenanceRecords
            .Include(r => r.Car)
            .FirstOrDefaultAsync(r =>
                r.Id == dto.MaintenanceRecordId);

        if (targetRecord == null)
        {
            return BadRequest(
                "Nurodytas priežiūros įrašas neegzistuoja.");
        }

        // Negalima perkelti paslaugos į svetimą automobilį.
        if (!CanAccessCar(targetRecord.Car))
        {
            return NotFound("Techninės priežiūros įrašas nerastas.");
        }

        service.MaintenanceRecordId = dto.MaintenanceRecordId;
        service.Name = dto.Name;
        service.Description = dto.Description;
        service.Price = dto.Price;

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
        var service = await _context.Services
            .Include(s => s.MaintenanceRecord)
                .ThenInclude(r => r.Car)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (service == null)
        {
            return NotFound(new
            {
                message = $"Paslauga su ID {id} nerasta."
            });
        }

        if (!CanAccessCar(service.MaintenanceRecord.Car))
        {
            return NotFound(new
            {
                message = $"Paslauga su ID {id} nerasta."
            });
        }

        _context.Services.Remove(service);

        await _context.SaveChangesAsync();

        return NoContent();
    }

    private string? GetCurrentUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
    }

    private bool CanAccessCar(Car car)
    {
        if (User.IsInRole("Admin") || User.IsInRole("Mechanic"))
        {
            return true;
        }

        var userId = GetCurrentUserId();

        return !string.IsNullOrWhiteSpace(userId)
            && car.UserId == userId;
    }

    private IQueryable<Service> GetAccessibleServices()
    {
        var query = _context.Services.AsQueryable();

        if (User.IsInRole("Admin") || User.IsInRole("Mechanic"))
        {
            return query;
        }

        var userId = GetCurrentUserId();

        if (string.IsNullOrWhiteSpace(userId))
        {
            return query.Where(s => false);
        }

        return query.Where(s =>
            s.MaintenanceRecord.Car.UserId == userId);
    }
}
