using AutoCare.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace AutoCare.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(
        AutoCareDbContext context,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        IConfiguration configuration)
    {
        // Sukuriame vaidmenis, jei jų dar nėra.
        string[] roles = { "Admin", "Mechanic", "User" };

        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var roleResult = await roleManager.CreateAsync(
                    new IdentityRole(role));

                EnsureSuccess(roleResult);
            }
        }

        // Sukuriame pradinį administratorių.
        var adminEmail = configuration["AdminSeed:Email"]
            ?? "admin@autocare.local";

        var admin = await userManager.FindByEmailAsync(adminEmail);

        if (admin == null)
        {
            var adminPassword = configuration["AdminSeed:Password"];

            if (string.IsNullOrWhiteSpace(adminPassword))
            {
                throw new InvalidOperationException(
                    "Nenurodytas pradinis administratoriaus slaptažodis.");
            }

            admin = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true
            };

            var createResult = await userManager.CreateAsync(
                admin, adminPassword);

            EnsureSuccess(createResult);
        }

        if (!await userManager.IsInRoleAsync(admin, "Admin"))
        {
            var roleResult = await userManager.AddToRoleAsync(
                admin, "Admin");

            EnsureSuccess(roleResult);
        }

        var cars = new List<Car>
        {
            new() { Make = "Volkswagen", Model = "Passat", Year = 2019, LicensePlate = "JMN234", Vin = "WVWZZZ3CZKE123456", Mileage = 98000 },
            new() { Make = "BMW", Model = "320d", Year = 2019, LicensePlate = "JKL321", Vin = "WBA8E11070K123456", Mileage = 115000 },
            new() { Make = "Ford", Model = "Focus", Year = 2016, LicensePlate = "MNP456", Vin = "WF0NXXGCHNGA12345", Mileage = 167000 },
            new() { Make = "Škoda", Model = "Octavia", Year = 2021, LicensePlate = "PQR567", Vin = "TMBJG7NE0M0123456", Mileage = 72000 },
            new() { Make = "Volvo", Model = "V60", Year = 2018, LicensePlate = "STU678", Vin = "YV1ZWBFV1J1234567", Mileage = 143000 },
            new() { Make = "Opel", Model = "Astra", Year = 2015, LicensePlate = "VWX789", Vin = "W0LPE6EGXF1234567", Mileage = 189000 },
            new() { Make = "Mercedes-Benz", Model = "C220", Year = 2020, LicensePlate = "YZA890", Vin = "WDD2050141F123456", Mileage = 86000 }
        };

        foreach (var car in cars)
        {
            bool exists = await context.Cars.AnyAsync(c =>
                c.LicensePlate == car.LicensePlate);

            if (!exists)
                context.Cars.Add(car);
        }

        await context.SaveChangesAsync();

        // Esamus automobilius be savininko priskiriame administratoriui.
        var carsWithoutOwner = await context.Cars
            .Where(car => car.UserId == null)
            .ToListAsync();

        foreach (var car in carsWithoutOwner)
        {
            car.UserId = admin.Id;
        }

        await context.SaveChangesAsync();


        var records = new[]
        {
            (Plate: "JMN234", Date: new DateTime(2026, 1, 15),
    Mileage: 118000, Description: "Variklio alyvos ir filtrų keitimas"),

(Plate: "JKL321", Date: new DateTime(2026, 4, 20),
    Mileage: 122000, Description: "Stabdžių sistemos patikra"),

(Plate: "MNP456", Date: new DateTime(2026, 2, 10),
    Mileage: 85000, Description: "Periodinė techninė priežiūra"),
            (Plate: "GHI789", Date: new DateTime(2026, 3, 5), Mileage: 152000, Description: "Pakabos patikra"),
            (Plate: "JMN234", Date: new DateTime(2026, 1, 25), Mileage: 95000, Description: "Variklio alyvos keitimas"),
            (Plate: "JMN234", Date: new DateTime(2026, 5, 12), Mileage: 98000, Description: "Padangų keitimas"),
            (Plate: "JKL321", Date: new DateTime(2026, 2, 18), Mileage: 110000, Description: "Variklio ir transmisijos patikra"),
            (Plate: "JKL321", Date: new DateTime(2026, 6, 3), Mileage: 115000, Description: "Stabdžių kaladėlių keitimas"),
            (Plate: "MNP456", Date: new DateTime(2026, 1, 8), Mileage: 163000, Description: "Oro filtro keitimas"),
            (Plate: "MNP456", Date: new DateTime(2026, 4, 14), Mileage: 167000, Description: "Aušinimo sistemos patikra"),
            (Plate: "PQR567", Date: new DateTime(2026, 2, 22), Mileage: 69000, Description: "Periodinė techninė priežiūra"),
            (Plate: "PQR567", Date: new DateTime(2026, 6, 11), Mileage: 72000, Description: "Stabdžių skysčio keitimas"),
            (Plate: "STU678", Date: new DateTime(2026, 1, 30), Mileage: 139000, Description: "Pakabos remontas"),
            (Plate: "STU678", Date: new DateTime(2026, 5, 18), Mileage: 143000, Description: "Variklio alyvos ir filtro keitimas"),
            (Plate: "VWX789", Date: new DateTime(2026, 3, 12), Mileage: 185000, Description: "Generatoriaus patikra"),
            (Plate: "VWX789", Date: new DateTime(2026, 6, 20), Mileage: 189000, Description: "Sankabos sistemos patikra"),
            (Plate: "YZA890", Date: new DateTime(2026, 2, 5), Mileage: 82000, Description: "Periodinė techninė priežiūra"),
            (Plate: "YZA890", Date: new DateTime(2026, 5, 25), Mileage: 86000, Description: "Oro kondicionavimo sistemos patikra")
        };

        foreach (var item in records)
        {
            var car = await context.Cars.SingleAsync(
                c => c.LicensePlate == item.Plate);

            bool exists = await context.MaintenanceRecords.AnyAsync(r =>
                r.CarId == car.Id && r.Description == item.Description);

            if (!exists)
            {
                context.MaintenanceRecords.Add(new MaintenanceRecord
                {
                    CarId = car.Id,
                    Date = DateTime.SpecifyKind(item.Date, DateTimeKind.Utc),
                    Mileage = item.Mileage,
                    Description = item.Description
                });
            }
        }

        await context.SaveChangesAsync();

        var serviceTemplates = new[]
        {
            ("Variklio alyvos keitimas", "Pakeista variklio alyva", 65.00m),
            ("Alyvos filtro keitimas", "Pakeistas alyvos filtras", 15.00m),
            ("Oro filtro keitimas", "Pakeistas variklio oro filtras", 25.00m),
            ("Stabdžių patikra", "Patikrintos stabdžių kaladėlės ir diskai", 30.00m),
            ("Pakabos patikra", "Patikrinti pakabos komponentai", 40.00m),
            ("Padangų keitimas", "Pakeistos sezoninės padangos", 50.00m),
            ("Aušinimo sistemos patikra", "Patikrinta aušinimo sistema", 35.00m),
            ("Diagnostika", "Atlikta kompiuterinė diagnostika", 45.00m)
        };

        var allRecords = await context.MaintenanceRecords
            .Include(r => r.Car)
            .ToListAsync();

        foreach (var record in allRecords)
        {
            // Kiekvienam įrašui priskiriame po dvi paslaugas,
            // jeigu jos dar nesukurtos.
            foreach (var template in serviceTemplates
                         .Skip(record.Id % serviceTemplates.Length)
                         .Take(2))
            {
                bool exists = await context.Services.AnyAsync(s =>
                    s.MaintenanceRecordId == record.Id &&
                    s.Name == template.Item1);

                if (!exists)
                {
                    context.Services.Add(new Service
                    {
                        MaintenanceRecordId = record.Id,
                        Name = template.Item1,
                        Description = template.Item2,
                        Price = template.Item3
                    });
                }
            }
        }

        await context.SaveChangesAsync();
    }

    private static void EnsureSuccess(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            var errors = string.Join(
                "; ",
                result.Errors.Select(error =>
                    $"{error.Code}: {error.Description}"));

            throw new InvalidOperationException(errors);
        }
    }
}
