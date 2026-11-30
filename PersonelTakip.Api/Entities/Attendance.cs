namespace PersonelTakip.Api.Entities;

// Giriş-çıkış kaydı: bir personelin bir gündeki işe başlama ve bitirme saati.
public class Attendance
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }          // Foreign key -> Employees tablosu
    public Employee? Employee { get; set; }      // İlişki (navigation property)
    public DateOnly WorkDate { get; set; }       // Hangi gün
    public TimeOnly CheckIn { get; set; }        // "İşe başladım" saati
    public TimeOnly? CheckOut { get; set; }      // "İşi bitirdim" saati (henüz çıkmadıysa boş)
}
