using PersonelTakip.Api.Entities;

namespace PersonelTakip.Api.Data;

// Tablo boşsa demo için birkaç örnek personel ekler.
public static class SeedData
{
    public static void Seed(AppDbContext db, ILogger logger)
    {
        if (db.Employees.Any())
            return;

        db.Employees.AddRange(
            new Employee { FirstName = "Ayşe", LastName = "Yılmaz", Email = "ayse@firma.com",
                MonthlySalary = 30000, ShiftStart = new TimeOnly(9, 0), ShiftEnd = new TimeOnly(18, 0),
                HireDate = new DateOnly(2025, 3, 1) },
            new Employee { FirstName = "Mehmet", LastName = "Kaya", Email = "mehmet@firma.com",
                MonthlySalary = 35000, ShiftStart = new TimeOnly(9, 0), ShiftEnd = new TimeOnly(18, 0),
                HireDate = new DateOnly(2024, 9, 15) },
            new Employee { FirstName = "Zeynep", LastName = "Demir", Email = "zeynep@firma.com",
                MonthlySalary = 28000, ShiftStart = new TimeOnly(8, 30), ShiftEnd = new TimeOnly(17, 30),
                HireDate = new DateOnly(2026, 11, 10) }
        );
        db.SaveChanges();
        logger.LogInformation("Demo verisi eklendi: 3 personel");
    }
}
