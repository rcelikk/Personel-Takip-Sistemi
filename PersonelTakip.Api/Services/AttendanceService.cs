using Microsoft.EntityFrameworkCore;
using PersonelTakip.Api.Data;
using PersonelTakip.Api.Dtos;
using PersonelTakip.Api.Entities;

namespace PersonelTakip.Api.Services;

public interface IAttendanceService
{
    Task<List<AttendanceDto>> GetByDateAsync(DateOnly? date, int? employeeId);
    Task<List<AttendanceDto>> GetByEmployeeAsync(int employeeId, int year, int month);
    Task<AttendanceDto> CheckInAsync(int employeeId);
    Task<AttendanceDto> CheckOutAsync(int employeeId);
    Task<AttendanceDto> AddManualAsync(ManualAttendanceRequest request);
    Task<bool> DeleteAsync(int id);
}

// Giriş-çıkış (mesai) kayıtlarının iş kuralları
public class AttendanceService : IAttendanceService
{
    private readonly AppDbContext _db;
    private readonly ICompanyClock _clock;
    private readonly ILogger<AttendanceService> _logger;

    public AttendanceService(AppDbContext db, ICompanyClock clock, ILogger<AttendanceService> logger)
    {
        _db = db;
        _clock = clock;
        _logger = logger;
    }

    // Bir günün kayıtları (tarih verilmezse bugün).
    // employeeId verilirse sadece o personelin kaydı (personel sadece kendini görür).
    public async Task<List<AttendanceDto>> GetByDateAsync(DateOnly? date, int? employeeId)
    {
        var day = date ?? _clock.Today;
        var query = _db.Attendances
            .Include(a => a.Employee)
            .Where(a => a.WorkDate == day);
        if (employeeId is not null)
            query = query.Where(a => a.EmployeeId == employeeId);
        var list = await query
            .OrderBy(a => a.Employee!.FirstName)
            .ThenBy(a => a.CheckIn)
            .ToListAsync();
        return list.Select(a => a.ToDto()).ToList();
    }

    // Bir personelin bir aydaki kayıtları
    public async Task<List<AttendanceDto>> GetByEmployeeAsync(int employeeId, int year, int month)
    {
        var first = new DateOnly(year, month, 1);
        var last = first.AddMonths(1).AddDays(-1);
        var list = await _db.Attendances
            .Include(a => a.Employee)
            .Where(a => a.EmployeeId == employeeId && a.WorkDate >= first && a.WorkDate <= last)
            .OrderBy(a => a.WorkDate)
            .ThenBy(a => a.CheckIn)
            .ToListAsync();
        return list.Select(a => a.ToDto()).ToList();
    }

    // "İşe başladım": bugünün kaydını şu anki saatle oluşturur
    public async Task<AttendanceDto> CheckInAsync(int employeeId)
    {
        var employee = await _db.Employees.FindAsync(employeeId)
                       ?? throw new KeyNotFoundException("Personel bulunamadı.");

        var today = _clock.Today;
        EnsureEmployedOn(employee, today);

        var hasOpenSession = await _db.Attendances.AnyAsync(a =>
            a.EmployeeId == employeeId &&
            a.WorkDate == today &&
            a.CheckOut == null);
        if (hasOpenSession)
            throw new ArgumentException("Açık bir oturumunuz var. Önce 'İşi bitirdim' demelisiniz.");

        var now = _clock.Now;
        var attendance = new Attendance
        {
            EmployeeId = employeeId,
            Employee = employee,
            WorkDate = today,
            CheckIn = new TimeOnly(now.Hour, now.Minute) // saniyeleri at
        };

        _db.Attendances.Add(attendance);
        await _db.SaveChangesAsync();

        _logger.LogInformation("İşe başladı: {EmployeeId} {FullName} saat {Time}",
            employeeId, $"{employee.FirstName} {employee.LastName}", attendance.CheckIn);
        return attendance.ToDto();
    }

    // "İşi bitirdim": bugünün AÇIK oturumuna çıkış saatini yazar
    public async Task<AttendanceDto> CheckOutAsync(int employeeId)
    {
        var today = _clock.Today;
        var attendance = await _db.Attendances
                             .Include(a => a.Employee)
                             .FirstOrDefaultAsync(a =>
                                 a.EmployeeId == employeeId &&
                                 a.WorkDate == today &&
                                 a.CheckOut == null)
                         ?? throw new ArgumentException(
                             "Açık bir oturumunuz yok. Önce 'İşe başladım' demelisiniz.");

        var now = _clock.Now;
        attendance.CheckOut = new TimeOnly(now.Hour, now.Minute);
        await _db.SaveChangesAsync();

        _logger.LogInformation("İşi bitirdi: {EmployeeId} saat {Time}", employeeId, attendance.CheckOut);
        return attendance.ToDto();
    }

    // Geçmiş bir gün için elle kayıt (örn. unutulan giriş-çıkış)
    public async Task<AttendanceDto> AddManualAsync(ManualAttendanceRequest r)
    {
        var employee = await _db.Employees.FindAsync(r.EmployeeId)
                       ?? throw new KeyNotFoundException("Personel bulunamadı.");

        if (r.CheckOut <= r.CheckIn)
            throw new ArgumentException("Çıkış saati, giriş saatinden sonra olmalı.");
        if (r.WorkDate > _clock.Today)
            throw new ArgumentException("İleri bir tarih için kayıt girilemez.");
        
        // Bugün için: çıkış saati şu anki saati geçemez (henüz yaşanmamış saat kaydedilemez)
        var now = _clock.Now;
        if (r.WorkDate == _clock.Today && r.CheckOut > new TimeOnly(now.Hour, now.Minute))
            throw new ArgumentException("Henüz gelmemiş bir saat için kayıt girilemez.");
        EnsureEmployedOn(employee, r.WorkDate);

        // Aynı gün başka oturumlar olabilir ama saatleri çakışmamalı
        var overlaps = await _db.Attendances.AnyAsync(a =>
            a.EmployeeId == r.EmployeeId &&
            a.WorkDate == r.WorkDate &&
            a.CheckIn < r.CheckOut &&
            (a.CheckOut == null || r.CheckIn < a.CheckOut));
        if (overlaps)
            throw new ArgumentException("Bu saatlerle çakışan başka bir oturum var.");

        var attendance = new Attendance
        {
            EmployeeId = r.EmployeeId,
            Employee = employee,
            WorkDate = r.WorkDate,
            CheckIn = r.CheckIn,
            CheckOut = r.CheckOut
        };
        _db.Attendances.Add(attendance);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Elle mesai kaydı eklendi: {EmployeeId} {Date} {In}-{Out}",
            r.EmployeeId, r.WorkDate, r.CheckIn, r.CheckOut);
        return attendance.ToDto();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var attendance = await _db.Attendances.FindAsync(id);
        if (attendance is null)
            return false;

        _db.Attendances.Remove(attendance);
        await _db.SaveChangesAsync();
        _logger.LogInformation("Mesai kaydı silindi: {AttendanceId}", id);
        return true;
    }

    // Personel o tarihte şirkette çalışıyor muydu?
    private static void EnsureEmployedOn(Employee e, DateOnly day)
    {
        if (day < e.HireDate)
            throw new ArgumentException("Bu tarih, personelin işe giriş tarihinden önce.");
        if (e.TerminationDate is not null && day > e.TerminationDate)
            throw new ArgumentException("Personel bu tarihte işten ayrılmış.");
    }
}