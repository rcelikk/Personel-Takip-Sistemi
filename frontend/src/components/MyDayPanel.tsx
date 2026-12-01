import { useEffect, useState } from 'react';
import { checkIn, checkOut, getMyAttendance, getTodayAttendance } from '../api';
import type { Attendance } from '../types';
import { currentMonthIso, formatDate, formatTime, todayIso } from '../format';
import { RecordsTable } from './AttendancePanel';

// PERSONEL ekranı: kendi "İşe başladım / İşi bitirdim" butonları ve kendi aylık kayıtları.
// Hangi personel olduğumuzu backend token'dan anlar; burada personel seçimi yok.
export default function MyDayPanel() {
  const [today, setToday] = useState<Attendance | null>(null);
  const [month, setMonth] = useState(currentMonthIso());
  const [records, setRecords] = useState<Attendance[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  async function loadToday() {
    try {
      const list = await getTodayAttendance();   // personel için sadece kendi kaydı döner
      setToday(list[0] ?? null);
    } catch (e) {
      setError((e as Error).message);
    }
  }

  async function loadRecords() {
    const [y, m] = month.split('-').map(Number);
    try {
      setRecords(await getMyAttendance(y, m));
    } catch (e) {
      setError((e as Error).message);
    }
  }

  useEffect(() => { loadToday(); }, []);
  useEffect(() => { loadRecords(); }, [month]);

  async function handle(action: 'in' | 'out') {
    setError(null);
    setBusy(true);
    try {
      if (action === 'in') await checkIn();
      else await checkOut();
      await loadToday();
      await loadRecords();
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusy(false);
    }
  }

  const status = !today ? 'none' : today.checkOut ? 'done' : 'working';

  return (
    <div className="stack">
      <section className="card today-card">
        <h2>Bugün · {formatDate(todayIso())}</h2>

        <div className="today-times">
          <div>
            <span className="stat-label">İşe başlama</span>
            <span className="stat-value">{formatTime(today?.checkIn ?? null)}</span>
          </div>
          <div>
            <span className="stat-label">İşi bitirme</span>
            <span className="stat-value">{formatTime(today?.checkOut ?? null)}</span>
          </div>
        </div>

        {error && <div className="alert">{error}</div>}

        <div className="today-actions">
          <button className="btn btn-success big" disabled={status !== 'none' || busy} onClick={() => handle('in')}>
            İşe başladım
          </button>
          <button className="btn btn-warning big" disabled={status !== 'working' || busy} onClick={() => handle('out')}>
            İşi bitirdim
          </button>
        </div>
        {status === 'done' && <p className="muted">Bugünkü mesainiz tamamlandı. İyi akşamlar!</p>}
      </section>

      <section className="card">
        <div className="card-header">
          <h2>Kayıtlarım</h2>
          <input type="month" value={month} onChange={(e) => setMonth(e.target.value)} />
        </div>
        <RecordsTable records={records} />
      </section>
    </div>
  );
}
