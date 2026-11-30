namespace PersonelTakip.Api.Entities;

// ENTITY: Veritabanındaki "Employees" tablosunun C# karşılığı.
// Her property bir sütun, her Employee nesnesi bir satırdır.
public class Employee
{
    public int Id { get; set; }                       // Primary key (otomatik artar)
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string Email { get; set; } = "";
    public decimal MonthlySalary { get; set; }        // Aylık brüt maaş
    public TimeOnly ShiftStart { get; set; }          // Mesai başlangıcı, örn. 09:00
    public TimeOnly ShiftEnd { get; set; }            // Mesai bitişi, örn. 18:00
    public DateOnly HireDate { get; set; }            // İşe giriş tarihi
    public DateOnly? TerminationDate { get; set; }    // İşten ayrılış (? = boş olabilir)
}
