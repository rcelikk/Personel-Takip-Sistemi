import { useEffect, useState } from 'react';
import { createEmployee, deleteEmployee, getEmployees } from './api';
import type { Employee, EmployeeRequest } from './types';
import EmployeeForm from './components/EmployeeForm';
import EmployeeTable from './components/EmployeeTable';
import AttendancePanel from './components/AttendancePanel';
import LeavesPanel from './components/LeavesPanel';
import PayrollPanel from './components/PayrollPanel';
import { formatMoney } from './format';
import './App.css';

type Tab = 'employees' | 'attendance' | 'leaves' | 'payroll';

const TABS: { key: Tab; label: string }[] = [
  { key: 'employees', label: 'Personel' },
  { key: 'attendance', label: 'Giriş-Çıkış' },
  { key: 'leaves', label: 'İzinler' },
  { key: 'payroll', label: 'Maaş Raporu' },
];

// Ana bileşen: personel listesini (state) tutar, sekmeleri yönetir,
// veriyi alt bileşenlere (props) dağıtır.
export default function App() {
  const [tab, setTab] = useState<Tab>('employees');
  const [employees, setEmployees] = useState<Employee[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  // Personel listesini API'den yükle
  async function loadEmployees() {
    try {
      setLoading(true);
      setError(null);
      setEmployees(await getEmployees());
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setLoading(false);
    }
  }

  // Sayfa ilk açıldığında bir kez çalışır
  useEffect(() => {
    loadEmployees();
  }, []);

  // Form gönderilince: API'ye ekle, sonra listeyi yenile.
  // Hata olursa form kendi içinde yakalayıp gösterir.
  async function handleCreate(data: EmployeeRequest) {
    await createEmployee(data);
    await loadEmployees();
  }

  async function handleDelete(employee: Employee) {
    const ok = window.confirm(
      `${employee.firstName} ${employee.lastName} silinsin mi? Giriş-çıkış ve izin kayıtları da silinir.`,
    );
    if (!ok) return;
    try {
      await deleteEmployee(employee.id);
      await loadEmployees();
    } catch (e) {
      setError((e as Error).message);
    }
  }

  const active = employees.filter((e) => !e.terminationDate);
  const totalSalary = active.reduce((sum, e) => sum + e.monthlySalary, 0);

  return (
    <div className="page">
      <header className="header">
        <h1>Personel Takip Sistemi</h1>
        <p className="subtitle">Personel, giriş-çıkış, izin ve maaş yönetimi</p>
      </header>

      <section className="stats">
        <div className="stat">
          <span className="stat-label">Toplam personel</span>
          <span className="stat-value">{employees.length}</span>
        </div>
        <div className="stat">
          <span className="stat-label">Aktif personel</span>
          <span className="stat-value">{active.length}</span>
        </div>
        <div className="stat">
          <span className="stat-label">Aylık maaş toplamı (aktif)</span>
          <span className="stat-value">{formatMoney(totalSalary)}</span>
        </div>
      </section>

      <nav className="tabs">
        {TABS.map((t) => (
          <button
            key={t.key}
            className={`tab ${tab === t.key ? 'active' : ''}`}
            onClick={() => setTab(t.key)}
          >
            {t.label}
          </button>
        ))}
      </nav>

      {error && <div className="alert">{error}</div>}

      {loading ? (
        <p className="muted">Yükleniyor...</p>
      ) : (
        <>
          {tab === 'employees' && (
            <main className="layout">
              <EmployeeForm onSubmit={handleCreate} />
              <section className="card">
                <div className="card-header">
                  <h2>Personel Listesi</h2>
                  <button className="btn btn-secondary" onClick={loadEmployees}>Yenile</button>
                </div>
                <EmployeeTable employees={employees} onDelete={handleDelete} />
              </section>
            </main>
          )}
          {tab === 'attendance' && <AttendancePanel employees={employees} />}
          {tab === 'leaves' && <LeavesPanel employees={employees} />}
          {tab === 'payroll' && <PayrollPanel />}
        </>
      )}
    </div>
  );
}
