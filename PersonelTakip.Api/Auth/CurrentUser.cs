using System.Security.Claims;

namespace PersonelTakip.Api.Auth;

// Token'ın içindeki bilgileri (claim) okumak için yardımcı metotlar.
// Controller'da "User" özelliği, isteği gönderen kişinin token'dan çözülmüş halidir.
public static class CurrentUser
{
    // Token'a yazdığımız claim adları (AuthService ile aynı olmalı)
    public const string UserIdClaim = "sub";
    public const string EmailClaim = "email";
    public const string NameClaim = "name";
    public const string RoleClaim = "role";
    public const string EmployeeIdClaim = "employeeId";

    public static int GetUserId(this ClaimsPrincipal user) =>
        int.Parse(user.FindFirst(UserIdClaim)!.Value);

    public static bool IsAdmin(this ClaimsPrincipal user) =>
        user.IsInRole("Admin");

    // Kullanıcı bir personele bağlıysa onun id'si, değilse null
    public static int? GetEmployeeId(this ClaimsPrincipal user) =>
        int.TryParse(user.FindFirst(EmployeeIdClaim)?.Value, out var id) ? id : null;

    // Bir personele bağlı olması gereken işlemlerde kullanılır (örn. işe başladım)
    public static int RequireEmployeeId(this ClaimsPrincipal user) =>
        user.GetEmployeeId()
        ?? throw new UnauthorizedAccessException("Bu işlem için hesabınızın bir personele bağlı olması gerekir.");
}
