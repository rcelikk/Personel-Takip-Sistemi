import { useEffect, useState, type FormEvent } from 'react';
import {
  addManualAttendance, checkIn, checkOut, deleteAttendance,
  getEmployeeAttendance, getTodayAttendance,
} from '../api';
import type { Attendance, Employee } from '../types';
import { currentMonthIso, formatDate, formatHours, formatTime, hoursBetween, todayIso } from '../format';

interface Props {
  employees: Employee[];
}

// Giriş-çıkış ekranı:
//  1) Bugün: her personel için "İşe başladım" / "İşi bitirdim" butonları
//  2) Geçmiş gün için elle kayıt
//  3) Seçilen personelin aylık kayıtları
export default function AttendancePanel({ employees }: Props) {
  const active = employees.filter((e) => !e.terminationDate);

  const [today, setToday] = useState<Attendance[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [busyId, setBusyId] = useState<number | null>(null);

  // Aylık kayıtlar
  const [selectedId, setSelectedId] = useState<number>(active[0]?.id ?? 0);
  const [month, setMonth] = useState(currentMonthIso());
  const [records, setRecords] = useState<Attendance[]>([]);

  // Elle kayıt formu
  const [manual, setManual] = useState({ employeeId: 0, workDate: '', checkIn: '09:00', checkOut: '18:00' });
  const [manualError, setManualError] = useState<string | null>(null);

  async function loadToday() {
    try {
      setToday(await getTodayAttendance());
    } catch (e) {
      setError((e as Error).message);
    }
  }

  async function loadRecords() {
    if (!selectedId) return;
    const [y, m] = month.split('-').map(Number);
    try {
      setRecords(await getEmployeeAttendance(selectedId, y, m));
    } catch (e) {
      setError((e as Error).message);
    }
  }

  useEffect(() => { loadToday(); }, []);
  useEffect(() => { loadRecords(); }, [selectedId, month]);

  // İşe başladım / İşi bitirdim
  async function handleAction(employeeId: number, action: 'in' | 'out') {
    setError(null);
    setBusyId(employeeId);
    try {
      if (action === 'in') await checkIn(employeeId);
      else await checkOut(employeeId);
      await loadToday();
      if (employeeId === selectedId) await loadRecords();
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusyId(null);
    }
  }

  async function handleManual(e: FormEvent) {
    e.preventDefault();
    setManualError(null);
    try {
      await addManualAttendance({
        employeeId: Number(manual.employeeId),
        workDate: manual.workDate,
        checkIn: `${manual.checkIn}:00`,
        checkOut: `${manual.checkOut}:00`,
      });
      setManual({ ...manual, workDate: '' });
      await loadToday();
      await loadRecords();
    } catch (err) {
      setManualError((err as Error).message);
    }
  }

  async function handleDelete(record: Attendance) {
    if (!window.confirm(`${formatDate(record.workDate)} tarihli kayıt silinsin mi?`)) return;
    try {
      await deleteAttendance(record.id);
      await loadToday();
      await loadRecords();
    } catch (e) {
      setError((e as Error).message);
    }
  }

  return (
    <div className="stack">
      {/* 1) BUGÜN */}
      <section className="card">
        <div className="card-header">
          <h2>Bugün · {formatDate(todayIso())}</h2>
          <button className="btn btn-secondary" onClick={loadToday}>Yenile</button>
        </div>

        {error && <div className="alert">{error}</div>}

        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Personel</th>
                <th>Mesai</th>
                <th>Giriş</th>
                <th>Çıkış</th>
                <th>Durum</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              {active.map((emp) => {
                const rec = today.find((a) => a.employeeId === emp.id);
                const status = !rec ? 'none' : rec.checkOut ? 'done' : 'working';
                return (
                  <tr key={emp.id}>
                    <td className="strong">{emp.firstName} {emp.lastName}</td>
                    <td className="muted">{formatTime(emp.shiftStart)} – {formatTime(emp.shiftEnd)}</td>
                    <td>{formatTime(rec?.checkIn ?? null)}</td>
                    <td>{formatTime(rec?.checkOut ?? null)}</td>
                    <td>
                      {status === 'none' && <span className="badge badge-gray">Gelmedi</span>}
                      {status === 'working' && <span className="badge badge-blue">Çalışıyor</span>}
                      {status === 'done' && <span className="badge badge-green">Bitirdi</span>}
                    </td>
                    <td className="right actions">
                      <button
                        className="btn btn-success"
                        disabled={status !== 'none' || busyId === emp.id}
                        onClick={() => handleAction(emp.id, 'in')}
                      >
                        İşe başladım
                      </button>
                      <button
                        className="btn btn-warning"
                        disabled={status !== 'working' || busyId === emp.id}
                        onClick={() => handleAction(emp.id, 'out')}
                      >
                        İşi bitirdim
                      </button>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      </section>

      <div className="layout">
        {/* 2) ELLE KAYIT */}
        <form className="card form" onSubmit={handleManual}>
          <h2>Geçmiş Gün İçin Kayıt</h2>
          <p className="muted small">Unutulan giriş-çıkışlar için.</p>
          <label>
            Personel
            <select
              value={manual.employeeId}
              onChange={(e) => setManual({ ...manual, employeeId: Number(e.target.value) })}
              required
            >
              <option value={0} disabled>Seçiniz</option>
              {active.map((emp) => (
                <option key={emp.id} value={emp.id}>{emp.firstName} {emp.lastName}</option>
              ))}
            </select>
          </label>
          <label>
            Tarih
            <input type="date" value={manual.workDate} max={todayIso()}
              onChange={(e) => setManual({ ...manual, workDate: e.target.value })} required />
          </label>
          <div className="row">
            <label>
              Giriş
              <input type="time" value={manual.checkIn}
                onChange={(e) => setManual({ ...manual, checkIn: e.target.value })} required />
            </label>
            <label>
              Çıkış
              <input type="time" value={manual.checkOut}
                onChange={(e) => setManual({ ...manual, checkOut: e.target.value })} required />
            </label>
          </div>
          {manualError && <div className="alert">{manualError}</div>}
          <button className="btn btn-primary" type="submit">Kaydı Ekle</button>
        </form>

        {/* 3) AYLIK KAYITLAR */}
        <section className="card">
          <div className="card-header">
            <h2>Aylık Kayıtlar</h2>
            <div className="toolbar">
              <select value={selectedId} onChange={(e) => setSelectedId(Number(e.target.value))}>
                {employees.map((emp) => (
                  <option key={emp.id} value={emp.id}>{emp.firstName} {emp.lastName}</option>
                ))}
              </select>
              <input type="month" value={month} onChange={(e) => setMonth(e.target.value)} />
            </div>
          </div>

          {records.length === 0 ? (
            <p className="muted">Bu ay için kayıt yok.</p>
          ) : (
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Tarih</th>
                    <th>Giriş</th>
                    <th>Çıkış</th>
                    <th className="right">Süre</th>
                    <th></th>
                  </tr>
                </thead>
                <tbody>
                  {records.map((r) => {
                    const hours = hoursBetween(r.checkIn, r.checkOut);
                    return (
                      <tr key={r.id}>
                        <td>{formatDate(r.workDate)}</td>
                        <td>{formatTime(r.checkIn)}</td>
                        <td>{formatTime(r.checkOut)}</td>
                        <td className="right">{hours === null ? '—' : formatHours(hours)}</td>
                        <td className="right">
                          <button className="btn btn-danger" onClick={() => handleDelete(r)}>Sil</button>
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>
          )}
        </section>
      </div>
    </div>
  );
}
