import type { Employee } from '../types';

interface Props {
  employees: Employee[];
  onDelete: (employee: Employee) => void;
}

// Yardımcı biçimlendirme fonksiyonları
const formatMoney = (value: number) =>
  value.toLocaleString('tr-TR', { style: 'currency', currency: 'TRY' });

const formatDate = (value: string) =>
  new Date(`${value}T00:00:00`).toLocaleDateString('tr-TR');

const formatTime = (value: string) => value.slice(0, 5); // "09:00:00" -> "09:00"

// Personel tablosu: sadece gösterir, veriyi kendisi çekmez (App'ten alır)
export default function EmployeeTable({ employees, onDelete }: Props) {
  if (employees.length === 0) {
    return <p className="muted">Henüz personel yok. Soldaki formdan ekleyebilirsiniz.</p>;
  }

  return (
    <div className="table-wrap">
      <table>
        <thead>
          <tr>
            <th>Ad Soyad</th>
            <th>E-posta</th>
            <th>Mesai</th>
            <th>İşe giriş</th>
            <th>Durum</th>
            <th className="right">Aylık maaş</th>
            <th></th>
          </tr>
        </thead>
        <tbody>
          {employees.map((e) => (
            <tr key={e.id}>
              <td className="strong">{e.firstName} {e.lastName}</td>
              <td className="muted">{e.email}</td>
              <td>{formatTime(e.shiftStart)} – {formatTime(e.shiftEnd)}</td>
              <td>{formatDate(e.hireDate)}</td>
              <td>
                {e.terminationDate ? (
                  <span className="badge badge-gray">Ayrıldı ({formatDate(e.terminationDate)})</span>
                ) : (
                  <span className="badge badge-green">Aktif</span>
                )}
              </td>
              <td className="right">{formatMoney(e.monthlySalary)}</td>
              <td className="right">
                <button className="btn btn-danger" onClick={() => onDelete(e)}>
                  Sil
                </button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
