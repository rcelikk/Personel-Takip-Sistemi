using System.ComponentModel.DataAnnotations;
using PersonelTakip.Api.Entities;

namespace PersonelTakip.Api.Dtos;

public record LeaveDto(
    int Id,
    int EmployeeId,
    string EmployeeName,
    DateOnly StartDate,
    DateOnly EndDate,
    LeaveType Type,
    LeaveStatus Status,
    string? Note);

// İzin ekleme / talep etme isteği.
// Personel gönderirse EmployeeId dikkate alınmaz, token'daki personel kullanılır.
public class LeaveRequest
{
    public int EmployeeId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public LeaveType Type { get; set; }
    [MaxLength(200)] public string? Note { get; set; }
}

public static class LeaveMapping
{
    public static LeaveDto ToDto(this Leave l) => new(
        l.Id, l.EmployeeId,
        $"{l.Employee?.FirstName} {l.Employee?.LastName}".Trim(),
        l.StartDate, l.EndDate, l.Type, l.Status, l.Note);
}
