import { useEffect, useState } from 'react';
import { createEmployee, deleteEmployee, getEmployees } from './api';
import { AUTH_EXPIRED_EVENT, clearLogin, getSavedUser } from './auth';
import type { Employee, EmployeeRequest, UserInfo } from './types';
import LoginPage from './components/LoginPage';
import EmployeeForm from './components/EmployeeForm';
import EmployeeTable from './components/EmployeeTable';
import AttendancePanel from './components/AttendancePanel';
import MyDayPanel from './components/MyDayPanel';
import LeavesPanel from './components/LeavesPanel';
import PayrollPanel from './components/PayrollPanel';
import { formatMoney } from './format';
import './App.css';
import ConfirmDialog from './components/ConfirmDialog';

// En üst bileşen: kim giriş yaptı? -> giriş ekranı mı, yönetici ekranı mı, personel ekranı mı?
export default function App() {
  const [user, setUser] = useState<UserInfo | null>(getSavedUser());

  // Token süresi dolarsa (API 401 dönerse) giriş ekranına dön
  useEffect(() => {
    const onExpired = () => setUser(null);
    window.addEventListener(AUTH_EXPIRED_EVENT, onExpired);
    return () => window.removeEventListener(AUTH_EXPIRED_EVENT, onExpired);
  }, []);

  function logout() {
    clearLogin();
    setUser(null);
  }

  if (!user) return <LoginPage onLogin={setUser} />;

  return (
    <div className="page">
      <header className="header">
        <div>
          <h1>Personel Takip Sistemi</h1>
          <p className="subtitle">Personel, giriş-çıkış, izin ve maaş yönetimi · MVP</p>
        </div>
        <div className="user-box">
          <div>
            <div className="strong">{user.displayName}</div>
            <div className="muted small-text">{user.role === 'Admin' ? 'Yönetici' : 'Personel'} · {user.email}</div>
          </div>
          <button className="btn btn-secondary" onClick={logout}>Çıkış</button>
        </div>
      </header>

      {user.role === 'Admin' ? <AdminView /> : <EmployeeView />}
    </div>
  );
}

// ---------------- PERSONEL GÖRÜNÜMÜ ----------------
type EmployeeTab = 'today' | 'leaves' | 'payroll';

function EmployeeView() {
  const [tab, setTab] = useState<EmployeeTab>('today');
  return (
    <>
      <Tabs
        value={tab}
        onChange={setTab}
        items={[
          { key: 'today', label: 'Bugün' },
          { key: 'leaves', label: 'İzinlerim' },
          { key: 'payroll', label: 'Maaşım' },
        ]}
      />
      {tab === 'today' && <MyDayPanel />}
      {tab === 'leaves' && <LeavesPanel isAdmin={false} employees={[]} />}
      {tab === 'payroll' && <PayrollPanel mine />}
    </>
  );
}

// ---------------- YÖNETİCİ GÖRÜNÜMÜ ----------------
type AdminTab = 'employees' | 'attendance' | 'leaves' | 'payroll';

function AdminView() {
  const [tab, setTab] = useState<AdminTab>('employees');
  const [employees, setEmployees] = useState<Employee[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [toDelete, setToDelete] = useState<Employee | null>(null);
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

  // Sil'e basılınca: hemen silme, önce onay penceresini aç
  function handleDelete(employee: Employee) {
    setToDelete(employee);
  }

  // Pencerede "Sil" onaylanınca: gerçekten sil
  async function confirmDelete() {
    if (!toDelete) return;
    const employee = toDelete;
    setToDelete(null);   // pencereyi kapat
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
    <>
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

      <Tabs
        value={tab}
        onChange={setTab}
        items={[
          { key: 'employees', label: 'Personel' },
          { key: 'attendance', label: 'Giriş-Çıkış' },
          { key: 'leaves', label: 'İzinler' },
          { key: 'payroll', label: 'Maaş Raporu' },
        ]}
      />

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
          {tab === 'leaves' && <LeavesPanel isAdmin employees={employees} />}
          {tab === 'payroll' && <PayrollPanel />}
        </>
      )}
      {toDelete && (
          <ConfirmDialog
              message={`${toDelete.firstName} ${toDelete.lastName} silinsin mi? Giriş hesabı, giriş-çıkış ve izin kayıtları da silinir.`}
              onConfirm={confirmDelete}
              onCancel={() => setToDelete(null)}
          />
      )}
    </>
  );
}

// ---------------- Ortak sekme çubuğu ----------------
function Tabs<T extends string>({ value, onChange, items }: {
  value: T;
  onChange: (key: T) => void;
  items: { key: T; label: string }[];
}) {
  return (
    <nav className="tabs">
      {items.map((t) => (
        <button key={t.key} className={`tab ${value === t.key ? 'active' : ''}`} onClick={() => onChange(t.key)}>
          {t.label}
        </button>
      ))}
    </nav>
  );
}
