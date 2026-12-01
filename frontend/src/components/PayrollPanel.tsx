import { useEffect, useState } from 'react';
import { getMyPayroll, getPayroll } from '../api';
import type { Payroll } from '../types';
import { currentMonthIso, formatHours, formatMoney } from '../format';

interface Props {
  mine?: boolean;   // true: personelin kendi maaşı, false: yöneticinin tüm personel raporu
}

// Maaş raporu: seçilen ay için hesaplanmış maaş
export default function PayrollPanel({ mine = false }: Props) {
  const [month, setMonth] = useState(currentMonthIso());
  const [rows, setRows] = useState<Payroll[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(false);

  async function load() {
    const [y, m] = month.split('-').map(Number);
    setLoading(true);
    setError(null);
    try {
      setRows(mine ? await getMyPayroll(y, m) : await getPayroll(y, m));
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => { load(); }, [month]);

  const totalNet = rows.reduce((sum, r) => sum + r.netSalary, 0);
  const totalDeduction = rows.reduce((sum, r) => sum + r.deduction, 0);

  return (
    <div className="stack">
      <section className="card">
        <div className="card-header">
          <h2>{mine ? 'Maaşım' : 'Maaş Raporu'}</h2>
          <div className="toolbar">
            <input type="month" value={month} onChange={(e) => setMonth(e.target.value)} />
            <button className="btn btn-secondary" onClick={load}>Hesapla</button>
          </div>
        </div>

        {error && <div className="alert">{error}</div>}

        {loading ? (
          <p className="muted">Hesaplanıyor...</p>
        ) : (
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Personel</th>
                  <th className="right">Aylık maaş</th>
                  <th className="right">Saatlik ücret</th>
                  <th className="right">Çalışılan</th>
                  <th className="right">Eksik saat</th>
                  <th className="right">Gelmedi</th>
                  <th className="right">Ücretli izin</th>
                  <th className="right">Ücretsiz izin</th>
                  <th className="right">Kadro dışı gün</th>
                  <th className="right">Kesinti</th>
                  <th className="right">Net maaş</th>
                </tr>
              </thead>
              <tbody>
                {rows.map((r) => (
                  <tr key={r.employeeId}>
                    <td className="strong">{r.employeeName}</td>
                    <td className="right">{formatMoney(r.monthlySalary)}</td>
                    <td className="right muted">{formatMoney(r.hourlyRate)}</td>
                    <td className="right">{formatHours(r.workedHours)}</td>
                    <td className="right">{formatHours(r.missingHours)}</td>
                    <td className="right">{r.absentDays} gün</td>
                    <td className="right">{r.paidLeaveDays} gün</td>
                    <td className="right">{r.unpaidLeaveDays} gün</td>
                    <td className="right">{r.notEmployedDays} gün</td>
                    <td className="right negative">−{formatMoney(r.deduction)}</td>
                    <td className="right strong">{formatMoney(r.netSalary)}</td>
                  </tr>
                ))}
              </tbody>
              {!mine && rows.length > 0 && (
                <tfoot>
                  <tr>
                    <td className="strong">Toplam</td>
                    <td colSpan={8}></td>
                    <td className="right negative strong">−{formatMoney(totalDeduction)}</td>
                    <td className="right strong">{formatMoney(totalNet)}</td>
                  </tr>
                </tfoot>
              )}
            </table>
          </div>
        )}
      </section>

      <section className="card info">
        <h2>Hesaplama kuralları</h2>
        <ul>
          <li><b>Saatlik ücret</b> = aylık maaş ÷ (ayın iş günü × günlük mesai saati). Hafta sonları iş günü sayılmaz.</li>
          <li><b>Eksik saat</b>: geç gelme / erken çıkma. Sadece mesai saatleri içinde kalan süre sayılır (09:00–18:00 mesaisi olan biri 10:00–16:00 çalıştıysa 3 saat eksik).</li>
          <li><b>Gelmedi</b>: geçmiş bir iş günü için giriş kaydı yoksa tüm gün kesilir.</li>
          <li><b>Ücretli izin</b> kesilmez, <b>ücretsiz izin</b> tüm gün kesilir. Sadece <b>onaylanmış</b> izinler hesaba girer.</li>
          <li><b>Kadro dışı gün</b>: işe girişten önceki veya ayrılıştan sonraki iş günleri ödenmez.</li>
          <li>Bugün ve ileri tarihler, gün henüz tamamlanmadığı için kesintiye girmez. Fazla mesai ödenmez.</li>
        </ul>
      </section>
    </div>
  );
}
