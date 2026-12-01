import { useState, type FormEvent } from 'react';
import type { EmployeeRequest } from '../types';

interface Props {
  onSubmit: (data: EmployeeRequest) => Promise<void>;
}

// Formdaki alanların başlangıç değerleri (input'lar metin tuttuğu için hepsi string)
const emptyForm = {
  firstName: '',
  lastName: '',
  email: '',
  monthlySalary: '',
  shiftStart: '09:00',
  shiftEnd: '18:00',
  hireDate: '',
  terminationDate: '',
  password: '',
};

// Personel ekleme formu
export default function EmployeeForm({ onSubmit }: Props) {
  const [form, setForm] = useState(emptyForm);
  const [error, setError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);

  // Bir alan değişince sadece o alanı güncelle
  function update(field: keyof typeof emptyForm, value: string) {
    setForm((prev) => ({ ...prev, [field]: value }));
  }

  async function handleSubmit(e: FormEvent) {
    e.preventDefault(); // sayfanın yenilenmesini engelle
    setError(null);
    setSaving(true);
    try {
      // Form değerlerini API'nin beklediği şekle çevir
      await onSubmit({
        firstName: form.firstName,
        lastName: form.lastName,
        email: form.email,
        monthlySalary: Number(form.monthlySalary),
        shiftStart: `${form.shiftStart}:00`,
        shiftEnd: `${form.shiftEnd}:00`,
        hireDate: form.hireDate,
        terminationDate: form.terminationDate || null,
        password: form.password || null,
      });
      setForm(emptyForm); // başarılıysa formu temizle
    } catch (err) {
      setError((err as Error).message); // API'nin hata mesajını göster
    } finally {
      setSaving(false);
    }
  }

  return (
    <form className="card form" onSubmit={handleSubmit}>
      <h2>Yeni Personel</h2>

      <div className="row">
        <label>
          Ad
          <input value={form.firstName} onChange={(e) => update('firstName', e.target.value)} required />
        </label>
        <label>
          Soyad
          <input value={form.lastName} onChange={(e) => update('lastName', e.target.value)} required />
        </label>
      </div>

      <label>
        E-posta
        <input type="email" value={form.email} onChange={(e) => update('email', e.target.value)} required />
      </label>

      <label>
        Aylık maaş (TL)
        <input
          type="number"
          min="0"
          step="0.01"
          value={form.monthlySalary}
          onChange={(e) => update('monthlySalary', e.target.value)}
          required
        />
      </label>

      <div className="row">
        <label>
          Mesai başlangıcı
          <input type="time" value={form.shiftStart} onChange={(e) => update('shiftStart', e.target.value)} required />
        </label>
        <label>
          Mesai bitişi
          <input type="time" value={form.shiftEnd} onChange={(e) => update('shiftEnd', e.target.value)} required />
        </label>
      </div>

      <div className="row">
        <label>
          İşe giriş tarihi
          <input type="date" value={form.hireDate} onChange={(e) => update('hireDate', e.target.value)} required />
        </label>
        <label>
          İşten ayrılış (opsiyonel)
          <input
            type="date"
            value={form.terminationDate}
            onChange={(e) => update('terminationDate', e.target.value)}
          />
        </label>
      </div>

      <label>
        Giriş şifresi (en az 6 karakter)
        <input
          type="password"
          minLength={6}
          value={form.password}
          onChange={(e) => update('password', e.target.value)}
          required
        />
      </label>
      <p className="muted small">Personel bu e-posta ve şifreyle sisteme giriş yapar.</p>

      {error && <div className="alert">{error}</div>}

      <button className="btn btn-primary" type="submit" disabled={saving}>
        {saving ? 'Kaydediliyor...' : 'Personel Ekle'}
      </button>
    </form>
  );
}
