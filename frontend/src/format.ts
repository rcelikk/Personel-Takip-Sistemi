// Ekranda gösterim için ortak biçimlendirme fonksiyonları

export const formatMoney = (value: number) =>
  value.toLocaleString('tr-TR', { style: 'currency', currency: 'TRY' });

export const formatDate = (value: string) =>
  new Date(`${value}T00:00:00`).toLocaleDateString('tr-TR');

export const formatTime = (value: string | null) => (value ? value.slice(0, 5) : '—'); // "09:00:00" -> "09:00"

// Ondalık saati "7 sa 32 dk" biçiminde gösterir (7.53 -> "7 sa 32 dk")
export function formatHours(value: number): string {
  const totalMinutes = Math.round(value * 60);
  const hours = Math.floor(totalMinutes / 60);
  const minutes = totalMinutes % 60;

  if (hours === 0) return `${minutes} dk`;
  if (minutes === 0) return `${hours} sa`;
  return `${hours} sa ${minutes} dk`;
}

// "09:00:00" ile "16:30:00" arasındaki süre (saat)
export function hoursBetween(start: string, end: string | null): number | null {
  if (!end) return null;
  const toMin = (t: string) => Number(t.slice(0, 2)) * 60 + Number(t.slice(3, 5));
  return (toMin(end) - toMin(start)) / 60;
}

// Bugünün tarihi "2026-11-30" ve bu ay "2026-11" (tarayıcının yerel saatine göre)
export function todayIso(): string {
  const d = new Date();
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}
export const currentMonthIso = () => todayIso().slice(0, 7);
