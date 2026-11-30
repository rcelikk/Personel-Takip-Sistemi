import type {
  Attendance, Employee, EmployeeRequest, Leave, LeaveRequest,
  ManualAttendanceRequest, Payroll,
} from './types';

// API ile konuşan tüm kod bu dosyada. Bileşenler (component) fetch'i doğrudan kullanmaz.
// Adresler "/api/..." şeklinde göreli: Docker'da nginx, geliştirmede Vite bunu API'ye iletir.

// API'nin döndürdüğü hata mesajını okunabilir bir metne çevirir
async function readError(res: Response): Promise<string> {
  try {
    const body = await res.json();
    if (body.error) return body.error;                                   // bizim iş kuralı hatalarımız
    if (body.errors) return Object.values(body.errors).flat().join(' '); // [Required] vb. doğrulama hataları
    if (body.title) return body.title;
  } catch {
    // cevap JSON değilse aşağıdaki genel mesaja düş
  }
  return `İstek başarısız oldu (HTTP ${res.status})`;
}

// Tüm istekler için ortak yardımcı: isteği at, hata varsa fırlat, JSON'u döndür
async function request<T>(url: string, method = 'GET', body?: unknown): Promise<T> {
  const res = await fetch(url, {
    method,
    headers: body === undefined ? undefined : { 'Content-Type': 'application/json' },
    body: body === undefined ? undefined : JSON.stringify(body),
  });
  if (!res.ok) throw new Error(await readError(res));
  if (res.status === 204) return undefined as T;   // 204 No Content: gövde yok
  return res.json();
}

// ---- Personel ----
export const getEmployees = () => request<Employee[]>('/api/employees');
export const createEmployee = (data: EmployeeRequest) => request<Employee>('/api/employees', 'POST', data);
export const deleteEmployee = (id: number) => request<void>(`/api/employees/${id}`, 'DELETE');

// ---- Giriş-çıkış ----
export const getTodayAttendance = () => request<Attendance[]>('/api/attendance');
export const getEmployeeAttendance = (employeeId: number, year: number, month: number) =>
  request<Attendance[]>(`/api/attendance/employee/${employeeId}?year=${year}&month=${month}`);
export const checkIn = (employeeId: number) =>
  request<Attendance>(`/api/attendance/${employeeId}/check-in`, 'POST');
export const checkOut = (employeeId: number) =>
  request<Attendance>(`/api/attendance/${employeeId}/check-out`, 'POST');
export const addManualAttendance = (data: ManualAttendanceRequest) =>
  request<Attendance>('/api/attendance/manual', 'POST', data);
export const deleteAttendance = (id: number) => request<void>(`/api/attendance/${id}`, 'DELETE');

// ---- İzin ----
export const getLeaves = () => request<Leave[]>('/api/leaves');
export const createLeave = (data: LeaveRequest) => request<Leave>('/api/leaves', 'POST', data);
export const deleteLeave = (id: number) => request<void>(`/api/leaves/${id}`, 'DELETE');

// ---- Maaş ----
export const getPayroll = (year: number, month: number) =>
  request<Payroll[]>(`/api/payroll?year=${year}&month=${month}`);
