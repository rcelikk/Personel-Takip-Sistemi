import { useEffect, useState, type FormEvent } from 'react';
import { createLeave, deleteLeave, getLeaves } from '../api';
import type { Employee, Leave, LeaveType } from '../types';
import { formatDate } from '../format';

interface Props {
  employees: Employee[];
}

const emptyForm = { employeeId: 0, startDate: '', endDate: '', type: 'Paid' as LeaveType, note: '' };

// İzin ekranı: izin ekleme formu + izin listesi
export default function LeavesPanel({ employees }: Props) {
  const active = employees.filter((e) => !e.terminationDate);
  const [leaves, setLeaves] = useState<Leave[]>([]);
  const [form, setForm] = useState(emptyForm);
  const [error, setError] = useState<string | null>(null);
  const [listError, setListError] = useState<string | null>(null);

  async function load() {
    try {
      setLeaves(await getLeaves());
    } catch (e) {
      setListError((e as Error).message);
    }
  }

  useEffect(() => { load(); }, []);

  async function handleSubmit(e: FormEvent) {
    e.preventDefault();
    setError(null);
    try {
      await createLeave({
        employeeId: Number(form.employeeId),
        startDate: form.startDate,
        endDate: form.endDate,
        type: form.type,
        note: form.note || null,
      });
      setForm(emptyForm);
      await load();
    } catch (err) {
      setError((err as Error).message);
    }
  }

  async function handleDelete(leave: Leave) {
    if (!window.confirm(`${leave.employeeName} için izin silinsin mi?`)) return;
    try {
      await deleteLeave(leave.id);
      await load();
    } catch (e) {
      setListError((e as Error).message);
    }
  }

  // İzindeki iş günü sayısı (hafta sonları hariç)
  function workDayCount(l: Leave) {
    let count = 0;
    const d = new Date(`${l.startDate}T00:00:00`);
    const end = new Date(`${l.endDate}T00:00:00`);
    while (d <= end) {
      const day = d.getDay();
      if (day !== 0 && day !== 6) count++;
      d.setDate(d.getDate() + 1);
    }
    return count;
  }

  return (
    <div className="layout">
      <form className="card form" onSubmit={handleSubmit}>
        <h2>İzin Ekle</h2>
        <label>
          Personel
          <select value={form.employeeId}
            onChange={(e) => setForm({ ...form, employeeId: Number(e.target.value) })} required>
            <option value={0} disabled>Seçiniz</option>
            {active.map((emp) => (
              <option key={emp.id} value={emp.id}>{emp.firstName} {emp.lastName}</option>
            ))}
          </select>
        </label>
        <div className="row">
          <label>
            Başlangıç
            <input type="date" value={form.startDate}
              onChange={(e) => setForm({ ...form, startDate: e.target.value })} required />
          </label>
          <label>
            Bitiş
            <input type="date" value={form.endDate}
              onChange={(e) => setForm({ ...form, endDate: e.target.value })} required />
          </label>
        </div>
        <label>
          İzin türü
          <select value={form.type} onChange={(e) => setForm({ ...form, type: e.target.value as LeaveType })}>
            <option value="Paid">Ücretli izin (maaştan kesilmez)</option>
            <option value="Unpaid">Ücretsiz izin (maaştan kesilir)</option>
          </select>
        </label>
        <label>
          Not (opsiyonel)
          <input value={form.note} maxLength={200} onChange={(e) => setForm({ ...form, note: e.target.value })} />
        </label>
        {error && <div className="alert">{error}</div>}
        <button className="btn btn-primary" type="submit">İzni Kaydet</button>
      </form>

      <section className="card">
        <div className="card-header">
          <h2>İzinler</h2>
          <button className="btn btn-secondary" onClick={load}>Yenile</button>
        </div>
        {listError && <div className="alert">{listError}</div>}
        {leaves.length === 0 ? (
          <p className="muted">Kayıtlı izin yok.</p>
        ) : (
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Personel</th>
                  <th>Tarih aralığı</th>
                  <th className="right">İş günü</th>
                  <th>Tür</th>
                  <th>Not</th>
                  <th></th>
                </tr>
              </thead>
              <tbody>
                {leaves.map((l) => (
                  <tr key={l.id}>
                    <td className="strong">{l.employeeName}</td>
                    <td>{formatDate(l.startDate)} – {formatDate(l.endDate)}</td>
                    <td className="right">{workDayCount(l)}</td>
                    <td>
                      {l.type === 'Paid'
                        ? <span className="badge badge-green">Ücretli</span>
                        : <span className="badge badge-amber">Ücretsiz</span>}
                    </td>
                    <td className="muted">{l.note ?? '—'}</td>
                    <td className="right">
                      <button className="btn btn-danger" onClick={() => handleDelete(l)}>Sil</button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>
    </div>
  );
}
