using System.ComponentModel.DataAnnotations;
using PersonelTakip.Api.Entities;

namespace PersonelTakip.Api.Dtos;

// Giriş ekranından gelen istek
public class LoginRequest
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required] public string Password { get; set; } = "";
}

// Giriş yapan kullanıcının bilgisi (şifre hash'i ASLA dışarı çıkmaz)
public record UserDto(int Id, string Email, string DisplayName, UserRole Role, int? EmployeeId);

// Giriş başarılıysa dönen cevap: token + kullanıcı bilgisi
public record LoginResponse(string Token, DateTime ExpiresAtUtc, UserDto User);

public static class UserMapping
{
    public static UserDto ToDto(this User u) => new(u.Id, u.Email, u.DisplayName, u.Role, u.EmployeeId);
}
