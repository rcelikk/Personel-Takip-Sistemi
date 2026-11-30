namespace PersonelTakip.Api.Entities;

public enum LeaveType
{
    Paid,    // Ücretli izin: maaştan kesilmez
    Unpaid   // Ücretsiz izin: o günler maaştan kesilir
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
    public string? Note { get; set; }
}
