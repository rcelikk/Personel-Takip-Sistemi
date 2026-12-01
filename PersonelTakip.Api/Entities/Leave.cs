namespace PersonelTakip.Api.Entities;

public enum LeaveType
{
    Paid,    // Ücretli izin: maaştan kesilmez
    Unpaid   // Ücretsiz izin: o günler maaştan kesilir
}

// İzin talebinin durumu.
// Approved = 0 olması bilinçli: eski kayıtlar (bu alan eklenmeden önce girilenler) onaylı sayılsın.
public enum LeaveStatus
{
    Approved = 0,   // Onaylandı: maaş hesabına girer
    Pending = 1,    // Personel talep etti, yönetici onayı bekleniyor
    Rejected = 2    // Reddedildi: maaş hesabına girmez
}

// İzin kaydı: bir personelin başlangıç-bitiş tarihleri arasındaki izni.
public class Leave
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public LeaveType Type { get; set; }
    public LeaveStatus Status { get; set; }
    public string? Note { get; set; }
}
