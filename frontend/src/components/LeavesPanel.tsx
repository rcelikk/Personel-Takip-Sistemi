import { useEffect, useState, type FormEvent } from 'react';
import { approveLeave, createLeave, deleteLeave, getLeaves, rejectLeave } from '../api';
import type { Employee, Leave, LeaveStatus, LeaveType } from '../types';
import { formatDate } from '../format';
import ConfirmDialog from './ConfirmDialog';

interface Props {
  isAdmin: boolean;
  employees: Employee[];   // yönetici için personel listesi; personel için boş
}

const emptyForm = { employeeId: 0, startDate: '', endDate: '', type: 'Paid' as LeaveType, note: '' };

const STATUS_LABEL: Record<LeaveStatus, { text: string; css: string }> = {
  Approved: { text: 'Onaylandı', css: 'badge-green' },
  Pending: { text: 'Onay bekliyor', css: 'badge-amber' },
  Rejected: { text: 'Reddedildi', css: 'badge-red' },
};

// İzin ekranı (iki rol için ortak bileşen)
//  - Yönetici: herkese izin ekler (doğrudan onaylı), talepleri onaylar / reddeder
//  - Personel: kendine izin talep eder, sadece kendi izinlerini görür
export default function LeavesPanel({ isAdmin, employees }: Props) {
  const active = employees.filter((e) => !e.terminationDate);
  const [leaves, setLeaves] = useState<Leave[]>([]);
  const [form, setForm] = useState(emptyForm);
  const [error, setError] = useState<string | null>(null);
  const [listError, setListError] = useState<string | null>(null);
  const [toDelete, setToDelete] = useState<Leave | null>(null);

  async function load() {
    try {
      setLeaves(await getLeaves());   // backend role göre filtreler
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
        employeeId: isAdmin ? Number(form.employeeId) : 0,   // personelde backend token'ı kullanır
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

  // Liste üzerindeki işlemler (onayla / reddet / sil) için ortak yardımcı
  async function run(action: () => Promise<unknown>) {
    setListError(null);
    try {
      await action();
      await load();
    } catch (e) {
      setListError((e as Error).message);
    }
  }

  // Sil / Geri çek'e basılınca: önce onay penceresini aç
  function handleDelete(leave: Leave) {
    setToDelete(leave);
  }

  // Pencerede onaylanınca: gerçekten sil
  function confirmDelete() {
    if (!toDelete) return;
    const leave = toDelete;
    setToDelete(null);
    run(() => deleteLeave(leave.id));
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

  const pendingCount = leaves.filter((l) => l.status === 'Pending').length;

  return (
    <div className="layout">
      <form className="card form" onSubmit={handleSubmit}>
        <h2>{isAdmin ? 'İzin Ekle' : 'İzin Talep Et'}</h2>
        <p className="muted small">
          {isAdmin
            ? 'Yöneticinin eklediği izin doğrudan onaylı olur.'
            : 'Talebiniz yönetici onayladıktan sonra maaş hesabına yansır.'}
        </p>

        {isAdmin && (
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
        )}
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
        <button className="btn btn-primary" type="submit">{isAdmin ? 'İzni Kaydet' : 'Talep Gönder'}</button>
      </form>

      <section className="card">
        <div className="card-header">
          <h2>
            {isAdmin ? 'İzinler' : 'İzinlerim'}
            {isAdmin && pendingCount > 0 && <span className="badge badge-amber ml">{pendingCount} onay bekliyor</span>}
          </h2>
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
                  {isAdmin && <th>Personel</th>}
                  <th>Tarih aralığı</th>
                  <th className="right">İş günü</th>
                  <th>Tür</th>
                  <th>Durum</th>
                  <th>Not</th>
                  <th></th>
                </tr>
              </thead>
              <tbody>
                {leaves.map((l) => (
                  <tr key={l.id}>
                    {isAdmin && <td className="strong">{l.employeeName}</td>}
                    <td>{formatDate(l.startDate)} – {formatDate(l.endDate)}</td>
                    <td className="right">{workDayCount(l)}</td>
                    <td>{l.type === 'Paid' ? 'Ücretli' : 'Ücretsiz'}</td>
                    <td><span className={`badge ${STATUS_LABEL[l.status].css}`}>{STATUS_LABEL[l.status].text}</span></td>
                    <td className="muted">{l.note ?? '—'}</td>
                    <td className="right actions">
                      {isAdmin && l.status === 'Pending' && (
                        <>
                          <button className="btn btn-success" onClick={() => run(() => approveLeave(l.id))}>Onayla</button>
                          <button className="btn btn-warning" onClick={() => run(() => rejectLeave(l.id))}>Reddet</button>
                        </>
                      )}
                      {(isAdmin || l.status === 'Pending') && (
                        <button className="btn btn-danger" onClick={() => handleDelete(l)}>
                          {isAdmin ? 'Sil' : 'Geri çek'}
                        </button>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>
      {toDelete && (
          <ConfirmDialog
              message={isAdmin ? `${toDelete.employeeName} için izin silinsin mi?` : 'İzin talebiniz geri çekilsin mi?'}
              confirmText={isAdmin ? 'Sil' : 'Geri çek'}
              onConfirm={confirmDelete}
              onCancel={() => setToDelete(null)}
          />
      )}
    </div>
  );
}
