using Microsoft.AspNetCore.Identity;
using PersonelTakip.Api.Entities;

namespace PersonelTakip.Api.Data;

// Tablolar boşsa demo için örnek veri ekler.
public static class SeedData
{
    // Demo şifreleri (sadece geliştirme ortamı için!)
    public const string AdminEmail = "admin@firma.com";
    public const string AdminPassword = "Admin123!";
    public const string EmployeePassword = "Personel123!";

    public static void Seed(AppDbContext db, IPasswordHasher<User> hasher, ILogger logger)
    {
        SeedEmployees(db, logger);
        SeedNovemberDemo(db, logger);
        SeedUsers(db, hasher, logger);
    }

    // Kullanıcı tablosu boşsa: 1 yönetici hesabı + mevcut her personel için bir giriş hesabı
    private static void SeedUsers(AppDbContext db, IPasswordHasher<User> hasher, ILogger logger)
    {
        if (db.Users.Any())
            return;

        var admin = new User { Email = AdminEmail, DisplayName = "Sistem Yöneticisi", Role = UserRole.Admin };
        admin.PasswordHash = hasher.HashPassword(admin, AdminPassword);
        db.Users.Add(admin);

        foreach (var e in db.Employees.ToList())
        {
            var user = new User
            {
                Email = e.Email,
                DisplayName = $"{e.FirstName} {e.LastName}",
                Role = UserRole.Employee,
                EmployeeId = e.Id
            };
            user.PasswordHash = hasher.HashPassword(user, EmployeePassword);
            db.Users.Add(user);
        }

        db.SaveChanges();
        logger.LogInformation("Demo kullanıcı hesapları eklendi: 1 yönetici + personel hesapları");
    }

    private static void SeedEmployees(AppDbContext db, ILogger logger)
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

    // Kasım 2026 için örnek giriş-çıkış ve izin kayıtları (maaş hesabını göstermek için)
    private static void SeedNovemberDemo(AppDbContext db, ILogger logger)
    {
        if (db.Attendances.Any() || db.Leaves.Any())
            return;

        var ayse = db.Employees.FirstOrDefault(e => e.Email == "ayse@firma.com");
        var mehmet = db.Employees.FirstOrDefault(e => e.Email == "mehmet@firma.com");
        var zeynep = db.Employees.FirstOrDefault(e => e.Email == "zeynep@firma.com");
        if (ayse is null || mehmet is null || zeynep is null)
            return;

        void Add(Employee e, DateOnly day, int inH, int inM, int outH, int outM) =>
            db.Attendances.Add(new Attendance
            {
                EmployeeId = e.Id, WorkDate = day,
                CheckIn = new TimeOnly(inH, inM), CheckOut = new TimeOnly(outH, outM)
            });

        for (var day = new DateOnly(2026, 11, 2); day <= new DateOnly(2026, 11, 27); day = day.AddDays(1))
        {
            if (day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                continue;

            // Ayşe: 18 Kasım'da 10:00'da gelip 16:00'da çıktı, 24 Kasım'da 30 dk geç kaldı
            if (day.Day == 18) Add(ayse, day, 10, 0, 16, 0);
            else if (day.Day == 24) Add(ayse, day, 9, 30, 18, 0);
            else Add(ayse, day, 9, 0, 18, 0);

            // Mehmet: 12 Kasım'da gelmedi, 19-20 Kasım ücretli izinde
            if (day.Day != 12 && day.Day != 19 && day.Day != 20)
                Add(mehmet, day, 8, 55, 18, 5);

            // Zeynep: 10 Kasım'da işe başladı, 25 Kasım ücretsiz izin, 26 Kasım yarım gün
            if (day >= zeynep.HireDate && day.Day != 25)
            {
                if (day.Day == 26) Add(zeynep, day, 8, 30, 13, 30);
                else Add(zeynep, day, 8, 30, 17, 30);
            }
        }

        db.Leaves.AddRange(
            new Leave { EmployeeId = mehmet.Id, StartDate = new DateOnly(2026, 11, 19),
                EndDate = new DateOnly(2026, 11, 20), Type = LeaveType.Paid, Note = "Yıllık izin" },
            new Leave { EmployeeId = zeynep.Id, StartDate = new DateOnly(2026, 11, 25),
                EndDate = new DateOnly(2026, 11, 25), Type = LeaveType.Unpaid, Note = "Ücretsiz izin" }
        );

        db.SaveChanges();
        logger.LogInformation("Demo verisi eklendi: Kasım 2026 giriş-çıkış ve izin kayıtları");
    }
}
