using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PersonelTakip.Api.Data;
using PersonelTakip.Api.Dtos;
using PersonelTakip.Api.Entities;

namespace PersonelTakip.Api.Services;

// SERVICE: İş kurallarının olduğu katman.
// Veritabanıyla AppDbContext üzerinden konuşur, olanları ILogger ile loglar.
public class EmployeeService : IEmployeeService
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher<User> _hasher;
    private readonly ILogger<EmployeeService> _logger;

    // Dependency Injection: bu nesneleri biz "new"lemiyoruz, .NET bize veriyor (Program.cs'te kayıtlı)
    public EmployeeService(AppDbContext db, IPasswordHasher<User> hasher, ILogger<EmployeeService> logger)
    {
        _db = db;
        _hasher = hasher;
        _logger = logger;
    }

    public async Task<List<EmployeeDto>> GetAllAsync()
    {
        var employees = await _db.Employees
            .OrderBy(e => e.FirstName)
            .ToListAsync();

        return employees.Select(e => e.ToDto()).ToList();
    }

    public async Task<EmployeeDto?> GetByIdAsync(int id)
    {
        var employee = await _db.Employees.FindAsync(id);
        return employee?.ToDto();
    }

    // Personeli ekler ve aynı anda ona bir giriş hesabı (User) açar
    public async Task<EmployeeDto> CreateAsync(EmployeeRequest request)
    {
        Validate(request);
        if (string.IsNullOrWhiteSpace(request.Password))
            throw new ArgumentException("Yeni personel için giriş şifresi zorunlu.");

        var email = request.Email.Trim().ToLowerInvariant();
        if (await _db.Employees.AnyAsync(e => e.Email == email) || await _db.Users.AnyAsync(u => u.Email == email))
            throw new ArgumentException("Bu e-posta adresi zaten kullanılıyor.");

        var employee = new Employee();
        Apply(employee, request);

        var user = new User
        {
            Email = employee.Email,
            DisplayName = $"{employee.FirstName} {employee.LastName}",
            Role = UserRole.Employee,
            Employee = employee          // ilişki: EF Core önce Employee'yi kaydedip id'sini User'a yazar
        };
        user.PasswordHash = _hasher.HashPassword(user, request.Password);

        _db.Employees.Add(employee);
        _db.Users.Add(user);
        await _db.SaveChangesAsync();   // ikisi tek işlemde (transaction) kaydedilir

        _logger.LogInformation("Personel eklendi: {EmployeeId} {FullName} (giriş hesabı açıldı)",
            employee.Id, user.DisplayName);

        return employee.ToDto();
    }

    public async Task<EmployeeDto?> UpdateAsync(int id, EmployeeRequest request)
    {
        Validate(request);

        var employee = await _db.Employees.FindAsync(id);
        if (employee is null)
        {
            _logger.LogWarning("Güncellenecek personel bulunamadı: {EmployeeId}", id);
            return null;
        }

        var email = request.Email.Trim().ToLowerInvariant();
        if (await _db.Employees.AnyAsync(e => e.Email == email && e.Id != id) ||
            await _db.Users.AnyAsync(u => u.Email == email && u.EmployeeId != id))
            throw new ArgumentException("Bu e-posta adresi zaten kullanılıyor.");

        Apply(employee, request);

        // Bağlı giriş hesabını da güncel tut
        var user = await _db.Users.FirstOrDefaultAsync(u => u.EmployeeId == id);
        if (user is not null)
        {
            user.Email = employee.Email;
            user.DisplayName = $"{employee.FirstName} {employee.LastName}";
            if (!string.IsNullOrWhiteSpace(request.Password))
                user.PasswordHash = _hasher.HashPassword(user, request.Password);
        }

        await _db.SaveChangesAsync();   // UPDATE burada çalışır

        _logger.LogInformation("Personel güncellendi: {EmployeeId}", id);
        return employee.ToDto();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var employee = await _db.Employees.FindAsync(id);
        if (employee is null)
        {
            _logger.LogWarning("Silinecek personel bulunamadı: {EmployeeId}", id);
            return false;
        }

        // Giriş hesabı, giriş-çıkış ve izin kayıtları da silinir (AppDbContext'teki Cascade ayarı)
        _db.Employees.Remove(employee);
        await _db.SaveChangesAsync();   // DELETE burada çalışır

        _logger.LogInformation("Personel silindi: {EmployeeId}", id);
        return true;
    }

    // İŞ KURALLARI: [Required] gibi etiketlerle ifade edilemeyen kontroller
    private static void Validate(EmployeeRequest r)
    {
        if (r.ShiftEnd <= r.ShiftStart)
            throw new ArgumentException("Mesai bitişi, mesai başlangıcından sonra olmalı.");

        if (r.TerminationDate is not null && r.TerminationDate < r.HireDate)
            throw new ArgumentException("İşten ayrılış tarihi, işe giriş tarihinden önce olamaz.");
    }

    // İstekteki değerleri entity'ye kopyalar (ekleme ve güncellemede ortak)
    private static void Apply(Employee e, EmployeeRequest r)
    {
        e.FirstName = r.FirstName.Trim();
        e.LastName = r.LastName.Trim();
        e.Email = r.Email.Trim().ToLowerInvariant();
        e.MonthlySalary = r.MonthlySalary;
        e.ShiftStart = r.ShiftStart;
        e.ShiftEnd = r.ShiftEnd;
        e.HireDate = r.HireDate;
        e.TerminationDate = r.TerminationDate;
    }
}
