using System.ComponentModel.DataAnnotations;
using PersonelTakip.Api.Entities;

namespace PersonelTakip.Api.Dtos;

public record AttendanceDto(
    int Id,
    int EmployeeId,
    string EmployeeName,
    DateOnly WorkDate,
    TimeOnly CheckIn,
    TimeOnly? CheckOut);

// Geçmiş bir gün için elle kayıt girme isteği
public class ManualAttendanceRequest
{
    [Range(1, int.MaxValue)] public int EmployeeId { get; set; }
    public DateOnly WorkDate { get; set; }
    public TimeOnly CheckIn { get; set; }
    public TimeOnly CheckOut { get; set; }
}

public static class AttendanceMapping
{
    public static AttendanceDto ToDto(this Attendance a) => new(
        a.Id, a.EmployeeId,
        $"{a.Employee?.FirstName} {a.Employee?.LastName}".Trim(),
        a.WorkDate, a.CheckIn, a.CheckOut);
}
