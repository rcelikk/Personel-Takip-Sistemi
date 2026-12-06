using Microsoft.EntityFrameworkCore;
using PersonelTakip.Api.Data;
using PersonelTakip.Api.Dtos;
using PersonelTakip.Api.Entities;

namespace PersonelTakip.Api.Services;

public interface IPayrollService
{
    Task<List<PayrollDto>> CalculateAsync(int year, int month, int? employeeId = null);
}

// MAAŞ HESABI
//
// Kurallar (MVP varsayımları, tek yerde toplandı; kural değişirse sadece burası değişir):
//  1) İş günleri: Pazartesi-Cuma. Resmi tatiller şimdilik hesaba katılmıyor.
//  2) Günlük mesai = mesai bitişi - mesai başlangıcı (09:00-18:00 = 9 saat). Öğle arası düşülmüyor.
//  3) Saatlik ücret = aylık maaş / (ayın iş günü sayısı x günlük mesai saati)
//  4) Her iş günü için:
//     - İşe girişten önce / ayrılıştan sonra  -> o gün ödenmez
//     - Ücretli izin (onaylı)                 -> kesinti yok
//     - Ücretsiz izin (onaylı)                -> tüm gün kesilir
//       (Onay bekleyen / reddedilen izinler sayılmaz)
//     - Giriş-çıkış kaydı yok (geçmiş gün)    -> gelmedi, tüm gün kesilir
//     - Kayıt var                             -> sadece mesai saatleri içinde kalan süre sayılır,
//                                                eksik saat x saatlik ücret kesilir
//     - Bugün ve ileri tarihler               -> henüz tamamlanmadığı için kesinti yapılmaz
//  5) Fazla mesai ödenmiyor (mesai dışındaki süre sayılmıyor).
public class PayrollService : IPayrollService
{
    private readonly AppDbContext _db;
    private readonly ICompanyClock _clock;
    private readonly ILogger<PayrollService> _logger;

    public PayrollService(AppDbContext db, ICompanyClock clock, ILogger<PayrollService> logger)
    {
        _db = db;
        _clock = clock;
        _logger = logger;
    }

    public async Task<List<PayrollDto>> CalculateAsync(int year, int month, int? employeeId = null)
    {
        if (month < 1 || month > 12 || year < 2000 || year > 2100)
            throw new ArgumentException("Geçersiz yıl veya ay.");

        var first = new DateOnly(year, month, 1);
        var last = first.AddMonths(1).AddDays(-1);
        var today = _clock.Today;

        // Gerekli verileri tek seferde çek (her personel için ayrı sorgu atmamak için)
        // employeeId verilirse sadece o personel (personel kendi maaşını görür)
        var employeeQuery = _db.Employees.AsQueryable();
        if (employeeId is not null)
            employeeQuery = employeeQuery.Where(e => e.Id == employeeId);
        var employees = await employeeQuery.OrderBy(e => e.FirstName).ToListAsync();
        var attendances = await _db.Attendances
            .Where(a => a.WorkDate >= first && a.WorkDate <= last)
            .ToListAsync();
        var leaves = await _db.Leaves
            .Where(l => l.StartDate <= last && l.EndDate >= first)
            .Where(l => l.Status == LeaveStatus.Approved)   // sadece ONAYLI izinler hesaba girer
            .ToListAsync();

        // Ayın iş günleri (hafta içi)
        var workDays = new List<DateOnly>();
        for (var d = first; d <= last; d = d.AddDays(1))
            if (d.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))
                workDays.Add(d);

        var result = new List<PayrollDto>();

        foreach (var emp in employees)
        {
            var dailyHours = (decimal)(emp.ShiftEnd - emp.ShiftStart).TotalHours;
            var hourlyRate = emp.MonthlySalary / (workDays.Count * dailyHours);

            decimal workedHours = 0, missingHours = 0;
            int absentDays = 0, paidLeaveDays = 0, unpaidLeaveDays = 0, notEmployedDays = 0;

            foreach (var day in workDays)
            {
                // 1) Personel o gün şirkette değil miydi?
                if (day < emp.HireDate || (emp.TerminationDate is not null && day > emp.TerminationDate))
                {
                    notEmployedDays++;
                    continue;
                }

                // 2) İzinli mi?
                var leave = leaves.FirstOrDefault(l =>
                    l.EmployeeId == emp.Id && l.StartDate <= day && day <= l.EndDate);
                if (leave is not null)
                {
                    if (leave.Type == LeaveType.Paid) paidLeaveDays++;
                    else unpaidLeaveDays++;
                    continue;
                }
                
                // 3) O günün TÜM oturumları (günde birden fazla oturum olabilir)
                var records = attendances
                    .Where(a => a.EmployeeId == emp.Id && a.WorkDate == day)
                    .ToList();

                // 4) Bugün veya ileri bir tarih: gün henüz bitmedi, sadece kapanmış oturumları say, kesinti yok
                if (day >= today)
                {
                    foreach (var r in records.Where(r => r.CheckOut is not null))
                        workedHours += HoursInsideShift(emp, r.CheckIn, r.CheckOut!.Value);
                    continue;
                }

                // 5) Geçmiş gün, hiç oturum yok -> gelmedi
                if (records.Count == 0)
                {
                    absentDays++;
                    continue;
                }

                // 6) Geçmiş gün: bütün oturumların mesai içindeki sürelerini topla
                decimal worked = 0;
                foreach (var r in records)
                {
                    var checkOut = r.CheckOut ?? emp.ShiftEnd;   // çıkış unutulduysa mesai bitişi kabul edilir
                    worked += HoursInsideShift(emp, r.CheckIn, checkOut);
                }

                // Güvenlik: oturumlar bir şekilde çakışırsa günlük mesaiyi aşmasın
                worked = Math.Min(worked, dailyHours);

                workedHours += worked;
                missingHours += dailyHours - worked;
            }

            var deductedHours = missingHours + (absentDays + unpaidLeaveDays + notEmployedDays) * dailyHours;
            var deduction = Math.Round(deductedHours * hourlyRate, 2);
            var netSalary = Math.Max(0, emp.MonthlySalary - deduction);

            result.Add(new PayrollDto(
                emp.Id,
                $"{emp.FirstName} {emp.LastName}",
                emp.MonthlySalary,
                workDays.Count,
                Math.Round(dailyHours, 2),
                Math.Round(hourlyRate, 2),
                Math.Round(workedHours, 2),
                Math.Round(missingHours, 2),
                absentDays,
                paidLeaveDays,
                unpaidLeaveDays,
                notEmployedDays,
                deduction,
                Math.Round(netSalary, 2)));
        }

        _logger.LogInformation("Maaş hesaplandı: {Year}-{Month:00}, {Count} personel", year, month, result.Count);
        return result;
    }

    // Giriş-çıkış aralığının mesai saatleriyle kesişen kısmı (saat).
    // Örn. mesai 09-18, giriş 10:00 çıkış 16:00 -> 6 saat. Giriş 08:00 -> 09:00'dan sayılır.
    private static decimal HoursInsideShift(Employee emp, TimeOnly checkIn, TimeOnly checkOut)
    {
        var start = checkIn > emp.ShiftStart ? checkIn : emp.ShiftStart;
        var end = checkOut < emp.ShiftEnd ? checkOut : emp.ShiftEnd;
        if (end <= start)
            return 0;
        return (decimal)(end - start).TotalHours;
    }
}
