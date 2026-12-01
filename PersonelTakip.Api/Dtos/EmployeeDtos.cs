using System.ComponentModel.DataAnnotations;
using PersonelTakip.Api.Entities;

namespace PersonelTakip.Api.Dtos;

// DTO (Data Transfer Object): API'nin dışarıya gösterdiği / dışarıdan aldığı veri şekli.
// Entity'yi doğrudan açmıyoruz; böylece veritabanı değişince API sözleşmesi bozulmaz.

// API'den DIŞARI giden veri (cevap)
public record EmployeeDto(
    int Id,
    string FirstName,
    string LastName,
    string Email,
    decimal MonthlySalary,
    TimeOnly ShiftStart,
    TimeOnly ShiftEnd,
    DateOnly HireDate,
    DateOnly? TerminationDate);

// API'ye İÇERİ gelen veri (ekleme ve güncelleme isteği)
// [Required] gibi etiketler kurala uymayan isteği otomatik 400 Bad Request ile reddeder.
public class EmployeeRequest
{
    [Required, MaxLength(50)] public string FirstName { get; set; } = "";
    [Required, MaxLength(50)] public string LastName { get; set; } = "";
    [Required, EmailAddress, MaxLength(100)] public string Email { get; set; } = "";
    [Range(0, 10_000_000)] public decimal MonthlySalary { get; set; }
    public TimeOnly ShiftStart { get; set; } = new(9, 0);
    public TimeOnly ShiftEnd { get; set; } = new(18, 0);
    public DateOnly HireDate { get; set; }
    public DateOnly? TerminationDate { get; set; }

    // Personelin sisteme giriş şifresi.
    // Eklemede zorunlu; güncellemede boş bırakılırsa şifre değişmez.
    [MinLength(6)] public string? Password { get; set; }
}

// Entity -> DTO dönüşümü tek bir yerde
public static class EmployeeMapping
{
    public static EmployeeDto ToDto(this Employee e) => new(
        e.Id, e.FirstName, e.LastName, e.Email, e.MonthlySalary,
        e.ShiftStart, e.ShiftEnd, e.HireDate, e.TerminationDate);
}
