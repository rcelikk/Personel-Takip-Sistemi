namespace PersonelTakip.Api.Entities;

public enum UserRole
{
    Admin,      // Yönetici: personel, izin onayı, maaş raporu
    Employee    // Personel: sadece kendi giriş-çıkışı, izinleri ve maaşı
}

// Sisteme giriş yapan kullanıcı hesabı.
// Personel bilgisi (maaş, mesai) Employee tablosunda; giriş bilgisi (e-posta, şifre, rol) burada.
public class User
{
    public int Id { get; set; }
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";   // Şifrenin kendisi DEĞİL, hash'i saklanır
    public string DisplayName { get; set; } = "";
    public UserRole Role { get; set; }

    // Personel hesabıysa hangi personele ait olduğu. Yönetici hesabında boş olabilir.
    public int? EmployeeId { get; set; }
    public Employee? Employee { get; set; }
}
