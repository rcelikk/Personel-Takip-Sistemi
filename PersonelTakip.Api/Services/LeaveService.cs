using Microsoft.EntityFrameworkCore;
using PersonelTakip.Api.Data;
using PersonelTakip.Api.Dtos;
using PersonelTakip.Api.Entities;

namespace PersonelTakip.Api.Services;

public interface ILeaveService
{
    Task<List<LeaveDto>> GetAllAsync(int? employeeId);
    Task<LeaveDto> CreateByAdminAsync(LeaveRequest request);
    Task<LeaveDto> RequestByEmployeeAsync(int employeeId, LeaveRequest request);
    Task<LeaveDto> SetStatusAsync(int id, LeaveStatus status);
    Task<bool> DeleteAsync(int id, int? requesterEmployeeId);
}

// İzin kayıtlarının iş kuralları
//  - Yönetici izin eklerse doğrudan ONAYLI olur.
//  - Personel izin talep ederse BEKLEMEDE olur, yönetici onaylar veya reddeder.
//  - Maaş hesabına sadece onaylı izinler girer (PayrollService).
public class LeaveService : ILeaveService
{
    private readonly AppDbContext _db;
    private readonly ILogger<LeaveService> _logger;

    public LeaveService(AppDbContext db, ILogger<LeaveService> logger)
    {
        _db = db;
        _logger = logger;
    }

    // employeeId verilirse sadece o personelin izinleri (personel kendi izinlerini görür)
    public async Task<List<LeaveDto>> GetAllAsync(int? employeeId)
    {
        var query = _db.Leaves.Include(l => l.Employee).AsQueryable();
        if (employeeId is not null)
            query = query.Where(l => l.EmployeeId == employeeId);

        var list = await query.OrderByDescending(l => l.StartDate).ToListAsync();
        return list.Select(l => l.ToDto()).ToList();
    }

    public async Task<LeaveDto> CreateByAdminAsync(LeaveRequest r)
    {
        var leave = await CreateAsync(r.EmployeeId, r, LeaveStatus.Approved);
        _logger.LogInformation("Yönetici izin ekledi: {EmployeeId} {Start}-{End} ({Type})",
            leave.EmployeeId, leave.StartDate, leave.EndDate, leave.Type);
        return leave.ToDto();
    }

    public async Task<LeaveDto> RequestByEmployeeAsync(int employeeId, LeaveRequest r)
    {
        // İstekte başka bir EmployeeId yazsa bile token'daki personel kullanılır
        var leave = await CreateAsync(employeeId, r, LeaveStatus.Pending);
        _logger.LogInformation("İzin talep edildi: {EmployeeId} {Start}-{End} ({Type})",
            employeeId, leave.StartDate, leave.EndDate, leave.Type);
        return leave.ToDto();
    }

    // Onayla / reddet (sadece yönetici)
    public async Task<LeaveDto> SetStatusAsync(int id, LeaveStatus status)
    {
        var leave = await _db.Leaves.Include(l => l.Employee).FirstOrDefaultAsync(l => l.Id == id)
            ?? throw new KeyNotFoundException("İzin bulunamadı.");

        if (leave.Status != LeaveStatus.Pending)
            throw new ArgumentException("Sadece onay bekleyen izinler onaylanabilir veya reddedilebilir.");

        // Onaylarken, aynı tarihlere başka onaylı izin girilmiş mi tekrar kontrol et
        if (status == LeaveStatus.Approved)
            await EnsureNoOverlap(leave.EmployeeId, leave.StartDate, leave.EndDate, leave.Id);

        leave.Status = status;
        await _db.SaveChangesAsync();

        _logger.LogInformation("İzin {Status}: {LeaveId} ({EmployeeId})", status, id, leave.EmployeeId);
        return leave.ToDto();
    }

    // requesterEmployeeId: personel siliyorsa onun id'si, yönetici siliyorsa null
    public async Task<bool> DeleteAsync(int id, int? requesterEmployeeId)
    {
        var leave = await _db.Leaves.FindAsync(id);
        if (leave is null)
            return false;

        if (requesterEmployeeId is not null)
        {
            // Personel sadece KENDİ ve henüz ONAYLANMAMIŞ talebini geri çekebilir
            if (leave.EmployeeId != requesterEmployeeId)
                throw new UnauthorizedAccessException("Başka bir personelin iznini silemezsiniz.");
            if (leave.Status != LeaveStatus.Pending)
                throw new ArgumentException("Onaylanmış veya reddedilmiş izin geri çekilemez.");
        }

        _db.Leaves.Remove(leave);
        await _db.SaveChangesAsync();
        _logger.LogInformation("İzin silindi: {LeaveId}", id);
        return true;
    }

    // Ortak ekleme kuralları
    private async Task<Leave> CreateAsync(int employeeId, LeaveRequest r, LeaveStatus status)
    {
        var employee = await _db.Employees.FindAsync(employeeId)
            ?? throw new KeyNotFoundException("Personel bulunamadı.");

        if (r.EndDate < r.StartDate)
            throw new ArgumentException("İzin bitişi, başlangıçtan önce olamaz.");

        await EnsureNoOverlap(employeeId, r.StartDate, r.EndDate, null);

        var leave = new Leave
        {
            EmployeeId = employeeId,
            Employee = employee,
            StartDate = r.StartDate,
            EndDate = r.EndDate,
            Type = r.Type,
            Status = status,
            Note = r.Note?.Trim()
        };
        _db.Leaves.Add(leave);
        await _db.SaveChangesAsync();
        return leave;
    }

    // Aynı personelin bu tarihlerle çakışan (reddedilmemiş) başka bir izni var mı?
    private async Task EnsureNoOverlap(int employeeId, DateOnly start, DateOnly end, int? exceptLeaveId)
    {
        var overlaps = await _db.Leaves.AnyAsync(l =>
            l.EmployeeId == employeeId &&
            l.Id != exceptLeaveId &&
            l.Status != LeaveStatus.Rejected &&
            l.StartDate <= end && start <= l.EndDate);
        if (overlaps)
            throw new ArgumentException("Bu tarihlerle çakışan başka bir izin var.");
    }
}
