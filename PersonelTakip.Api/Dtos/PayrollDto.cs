namespace PersonelTakip.Api.Dtos;

// Bir personelin seçilen aydaki maaş hesabının sonucu
public record PayrollDto(
    int EmployeeId,
    string EmployeeName,
    decimal MonthlySalary,
    int WorkDaysInMonth,      // Ayın iş günü sayısı (hafta içi)
    decimal DailyHours,       // Günlük mesai saati (örn. 9-18 = 9)
    decimal HourlyRate,       // Saatlik ücret
    decimal WorkedHours,      // Mesai içinde çalışılan toplam saat
    decimal MissingHours,     // Geç gelme / erken çıkma nedeniyle eksik saat
    int AbsentDays,           // Kaydı olmayan (gelmediği) gün
    int PaidLeaveDays,
    int UnpaidLeaveDays,
    int NotEmployedDays,      // İşe girişten önceki / ayrılıştan sonraki iş günleri
    decimal Deduction,        // Toplam kesinti (TL)
    decimal NetSalary);       // Ödenecek maaş (TL)
