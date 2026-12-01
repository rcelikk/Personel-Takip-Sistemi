import type {
  Attendance, Employee, EmployeeRequest, Leave, LeaveRequest, LoginResponse,
  ManualAttendanceRequest, Payroll, UserInfo,
} from './types';
import { AUTH_EXPIRED_EVENT, clearLogin, getToken } from './auth';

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
    // cevap JSON değilse aşağıdaki genel mesajlara düş
  }
  if (res.status === 401) return 'Oturumunuz sona erdi, lütfen tekrar giriş yapın.';
  if (res.status === 403) return 'Bu işlem için yetkiniz yok.';
  return `İstek başarısız oldu (HTTP ${res.status})`;
}

// Tüm istekler için ortak yardımcı:
//  - token varsa "Authorization: Bearer <token>" başlığını ekler
//  - hata varsa fırlatır, yoksa JSON'u döndürür
async function request<T>(url: string, method = 'GET', body?: unknown): Promise<T> {
  const headers: Record<string, string> = {};
  if (body !== undefined) headers['Content-Type'] = 'application/json';
  const token = getToken();
  if (token) headers['Authorization'] = `Bearer ${token}`;

  const res = await fetch(url, {
    method,
    headers,
    body: body === undefined ? undefined : JSON.stringify(body),
  });

  // 401: token yok / geçersiz / süresi dolmuş -> oturumu kapat (giriş isteğinin kendisi hariç)
  if (res.status === 401 && !url.endsWith('/auth/login')) {
    clearLogin();
    window.dispatchEvent(new Event(AUTH_EXPIRED_EVENT));
  }

  if (!res.ok) throw new Error(await readError(res));
  if (res.status === 204) return undefined as T;   // 204 No Content: gövde yok
  return res.json();
}

// ---- Giriş ----
export const login = (email: string, password: string) =>
  request<LoginResponse>('/api/auth/login', 'POST', { email, password });
export const getMe = () => request<UserInfo>('/api/auth/me');

// ---- Personel (yönetici) ----
export const getEmployees = () => request<Employee[]>('/api/employees');
export const createEmployee = (data: EmployeeRequest) => request<Employee>('/api/employees', 'POST', data);
export const deleteEmployee = (id: number) => request<void>(`/api/employees/${id}`, 'DELETE');

// ---- Giriş-çıkış ----
// Yönetici: bugün herkesin kaydı / Personel: sadece kendi kaydı (backend filtreler)
export const getTodayAttendance = () => request<Attendance[]>('/api/attendance');
export const getMyAttendance = (year: number, month: number) =>
  request<Attendance[]>(`/api/attendance/me?year=${year}&month=${month}`);
export const getEmployeeAttendance = (employeeId: number, year: number, month: number) =>
  request<Attendance[]>(`/api/attendance/employee/${employeeId}?year=${year}&month=${month}`);
// Kim olduğumuz token'dan anlaşılır; adreste personel id'si yok
export const checkIn = () => request<Attendance>('/api/attendance/check-in', 'POST');
export const checkOut = () => request<Attendance>('/api/attendance/check-out', 'POST');
export const addManualAttendance = (data: ManualAttendanceRequest) =>
  request<Attendance>('/api/attendance/manual', 'POST', data);
export const deleteAttendance = (id: number) => request<void>(`/api/attendance/${id}`, 'DELETE');

// ---- İzin ----
export const getLeaves = () => request<Leave[]>('/api/leaves');
export const createLeave = (data: LeaveRequest) => request<Leave>('/api/leaves', 'POST', data);
export const approveLeave = (id: number) => request<Leave>(`/api/leaves/${id}/approve`, 'PUT');
export const rejectLeave = (id: number) => request<Leave>(`/api/leaves/${id}/reject`, 'PUT');
export const deleteLeave = (id: number) => request<void>(`/api/leaves/${id}`, 'DELETE');

// ---- Maaş ----
export const getPayroll = (year: number, month: number) =>
  request<Payroll[]>(`/api/payroll?year=${year}&month=${month}`);
export const getMyPayroll = (year: number, month: number) =>
  request<Payroll[]>(`/api/payroll/me?year=${year}&month=${month}`);
