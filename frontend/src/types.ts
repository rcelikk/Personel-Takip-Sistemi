// API'den gelen personel verisinin şekli (backend'deki EmployeeDto ile aynı)
export interface Employee {
  id: number;
  firstName: string;
  lastName: string;
  email: string;
  monthlySalary: number;
  shiftStart: string;      // "09:00:00"
  shiftEnd: string;        // "18:00:00"
  hireDate: string;        // "2026-12-01"
  terminationDate: string | null;
}

// API'ye gönderilen ekleme isteğinin şekli (backend'deki EmployeeRequest ile aynı)
export interface EmployeeRequest {
  firstName: string;
  lastName: string;
  email: string;
  monthlySalary: number;
  shiftStart: string;
  shiftEnd: string;
  hireDate: string;
  terminationDate: string | null;
  password: string | null;   // eklemede zorunlu, güncellemede boşsa şifre değişmez
}

// Giriş-çıkış kaydı (backend'deki AttendanceDto)
export interface Attendance {
  id: number;
  employeeId: number;
  employeeName: string;
  workDate: string;          // "2026-11-30"
  checkIn: string;           // "09:00:00"
  checkOut: string | null;   // henüz çıkmadıysa null
}

export interface ManualAttendanceRequest {
  employeeId: number;
  workDate: string;
  checkIn: string;
  checkOut: string;
}

export type LeaveType = 'Paid' | 'Unpaid';
export type LeaveStatus = 'Approved' | 'Pending' | 'Rejected';

// İzin kaydı (backend'deki LeaveDto)
export interface Leave {
  id: number;
  employeeId: number;
  employeeName: string;
  startDate: string;
  endDate: string;
  type: LeaveType;
  status: LeaveStatus;
  note: string | null;
}

export interface LeaveRequest {
  employeeId: number;
  startDate: string;
  endDate: string;
  type: LeaveType;
  note: string | null;
}

// Maaş hesabı satırı (backend'deki PayrollDto)
export interface Payroll {
  employeeId: number;
  employeeName: string;
  monthlySalary: number;
  workDaysInMonth: number;
  dailyHours: number;
  hourlyRate: number;
  workedHours: number;
  missingHours: number;
  absentDays: number;
  paidLeaveDays: number;
  unpaidLeaveDays: number;
  notEmployedDays: number;
  deduction: number;
  netSalary: number;
}

// ---- Giriş (authentication) ----
export type UserRole = 'Admin' | 'Employee';

// Giriş yapan kullanıcı (backend'deki UserDto)
export interface UserInfo {
  id: number;
  email: string;
  displayName: string;
  role: UserRole;
  employeeId: number | null;
}

export interface LoginResponse {
  token: string;
  expiresAtUtc: string;
  user: UserInfo;
}
