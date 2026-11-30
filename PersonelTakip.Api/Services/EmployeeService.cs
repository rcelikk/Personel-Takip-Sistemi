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
    private readonly ILogger<EmployeeService> _logger;

    // Dependency Injection: bu iki nesneyi biz "new"lemiyoruz, .NET bize veriyor (Program.cs'te kayıtlı)
    public EmployeeService(AppDbContext db, ILogger<EmployeeService> logger)
    {
        _db = db;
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

    public async Task<EmployeeDto> CreateAsync(EmployeeRequest request)
    {
        Validate(request);

        var employee = new Employee();
        Apply(employee, request);

        _db.Employees.Add(employee);
        await _db.SaveChangesAsync();   // INSERT burada çalışır

        _logger.LogInformation("Personel eklendi: {EmployeeId} {FullName}",
            employee.Id, $"{employee.FirstName} {employee.LastName}");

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

        Apply(employee, request);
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
