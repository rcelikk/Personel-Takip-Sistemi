import {useEffect, useState} from 'react';
import {checkIn, checkOut, getMyAttendance, getTodayAttendance} from '../api';
import type {Attendance} from '../types';
import {currentMonthIso, formatDate, formatHours, formatTime, hoursBetween, todayIso} from '../format';
import {RecordsTable} from './AttendancePanel';

// PERSONEL ekranı: kendi "İşe başladım / İşi bitirdim" butonları ve kendi aylık kayıtları.
// Hangi personel olduğumuzu backend token'dan anlar; burada personel seçimi yok.
export default function MyDayPanel() {
    const [sessions, setSessions] = useState<Attendance[]>([]);
    const [month, setMonth] = useState(currentMonthIso());
    const [records, setRecords] = useState<Attendance[]>([]);
    const [error, setError] = useState<string | null>(null);
    const [busy, setBusy] = useState(false);

    async function loadToday() {
        try {
            const list = await getTodayAttendance();   // personel için sadece kendi kaydı döner
            setSessions(list);
        } catch (e) {
            setError((e as Error).message);
        }
    }

    async function loadRecords() {
        const [y, m] = month.split('-').map(Number);
        try {
            setRecords(await getMyAttendance(y, m));
        } catch (e) {
            setError((e as Error).message);
        }
    }

    useEffect(() => {
        loadToday();
    }, []);
    useEffect(() => {
        loadRecords();
    }, [month]);

    async function handle(action: 'in' | 'out') {
        setError(null);
        setBusy(true);
        try {
            if (action === 'in') await checkIn();
            else await checkOut();
            await loadToday();
            await loadRecords();
        } catch (e) {
            setError((e as Error).message);
        } finally {
            setBusy(false);
        }
    }

    // Çıkışı yapılmamış oturum = şu an çalışıyor (backend aynı anda en fazla bir tane olmasına izin verir)
    const openSession = sessions.find((s) => !s.checkOut);

    // Bugün kapanmış oturumların toplam süresi
    const totalHours = sessions.reduce((sum, s) => sum + (hoursBetween(s.checkIn, s.checkOut) ?? 0), 0);

    return (
        <div className="stack">
            <section className="card today-card">
                <h2>Bugün · {formatDate(todayIso())}</h2>

                <div className="today-times">
                    <div>
                        <span className="stat-label">Durum</span>
                        <span className="stat-value">
              {openSession ? `Çalışıyor (${formatTime(openSession.checkIn)}'den beri)` : 'Çalışmıyor'}
            </span>
                    </div>
                    <div>
                        <span className="stat-label">Bugün toplam</span>
                        <span className="stat-value">{formatHours(totalHours)}</span>
                    </div>
                </div>

                {sessions.length > 0 && (
                    <ul className="session-list">
                        {sessions.map((s) => (
                            <li key={s.id}>
                                {formatTime(s.checkIn)} – {s.checkOut ? formatTime(s.checkOut) : 'devam ediyor'}
                            </li>
                        ))}
                    </ul>
                )}

                {error && <div className="alert">{error}</div>}

                <div className="today-actions">
                    <button className="btn btn-success big" disabled={!!openSession || busy}
                            onClick={() => handle('in')}>
                        İşe başladım
                    </button>
                    <button className="btn btn-warning big" disabled={!openSession || busy}
                            onClick={() => handle('out')}>
                        İşi bitirdim
                    </button>
                </div>
            </section>
            <section className="card">
                <div className="card-header">
                    <h2>Kayıtlarım</h2>
                    <input type="month" value={month} onChange={(e) => setMonth(e.target.value)}/>
                </div>
                <RecordsTable records={records}/>
            </section>
        </div>
    );
}
