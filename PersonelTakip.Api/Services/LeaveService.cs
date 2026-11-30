using Microsoft.EntityFrameworkCore;
using PersonelTakip.Api.Data;
using PersonelTakip.Api.Dtos;
using PersonelTakip.Api.Entities;

namespace PersonelTakip.Api.Services;

public interface ILeaveService
{
    Task<List<LeaveDto>> GetAllAsync(int? employeeId);
    Task<LeaveDto> CreateAsync(LeaveRequest request);
    Task<bool> DeleteAsync(int id);
}

// İzin kayıtlarının iş kuralları
public class LeaveService : ILeaveService
{
    private readonly AppDbContext _db;
    private readonly ILogger<LeaveService> _logger;

    public LeaveService(AppDbContext db, ILogger<LeaveService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<List<LeaveDto>> GetAllAsync(int? employeeId)
    {
        var query = _db.Leaves.Include(l => l.Employee).AsQueryable();
        if (employeeId is not null)
            query = query.Where(l => l.EmployeeId == employeeId);

        var list = await query.OrderByDescending(l => l.StartDate).ToListAsync();
        return list.Select(l => l.ToDto()).ToList();
    }

    public async Task<LeaveDto> CreateAsync(LeaveRequest r)
    {
        var employee = await _db.Employees.FindAsync(r.EmployeeId)
            ?? throw new KeyNotFoundException("Personel bulunamadı.");

        if (r.EndDate < r.StartDate)
            throw new ArgumentException("İzin bitişi, başlangıçtan önce olamaz.");

        // Aynı personelin çakışan başka bir izni var mı?
        var overlaps = await _db.Leaves.AnyAsync(l =>
            l.EmployeeId == r.EmployeeId && l.StartDate <= r.EndDate && r.StartDate <= l.EndDate);
        if (overlaps)
            throw new ArgumentException("Bu tarihlerle çakışan başka bir izin var.");

        var leave = new Leave
        {
            EmployeeId = r.EmployeeId,
            Employee = employee,
            StartDate = r.StartDate,
            EndDate = r.EndDate,
            Type = r.Type,
            Note = r.Note?.Trim()
        };
        _db.Leaves.Add(leave);
        await _db.SaveChangesAsync();

        _logger.LogInformation("İzin eklendi: {EmployeeId} {Start}-{End} ({Type})",
            r.EmployeeId, r.StartDate, r.EndDate, r.Type);
        return leave.ToDto();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var leave = await _db.Leaves.FindAsync(id);
        if (leave is null)
            return false;

        _db.Leaves.Remove(leave);
        await _db.SaveChangesAsync();
        _logger.LogInformation("İzin silindi: {LeaveId}", id);
        return true;
    }
}
