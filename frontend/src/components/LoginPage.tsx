import { useState, type FormEvent } from 'react';
import { login } from '../api';
import { saveLogin } from '../auth';
import type { UserInfo } from '../types';

interface Props {
  onLogin: (user: UserInfo) => void;
}

// Giriş ekranı: e-posta + şifre -> API'den token al -> sakla -> uygulamaya geç
export default function LoginPage({ onLogin }: Props) {
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(false);

  async function handleSubmit(e: FormEvent) {
    e.preventDefault();
    setError(null);
    setLoading(true);
    try {
      const result = await login(email, password);
      saveLogin(result);          // token'ı tarayıcıda sakla
      onLogin(result.user);       // App'e "giriş yapıldı" haberini ver
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setLoading(false);
    }
  }

  return (
    <div className="login-page">
      <form className="card form login-card" onSubmit={handleSubmit}>
        <h1>Personel Takip Sistemi</h1>
        <p className="muted">Devam etmek için giriş yapın.</p>

        <label>
          E-posta
          <input type="email" value={email} onChange={(e) => setEmail(e.target.value)} required autoFocus />
        </label>
        <label>
          Şifre
          <input type="password" value={password} onChange={(e) => setPassword(e.target.value)} required />
        </label>

        {error && <div className="alert">{error}</div>}

        <button className="btn btn-primary" type="submit" disabled={loading}>
          {loading ? 'Giriş yapılıyor...' : 'Giriş Yap'}
        </button>

        <div className="demo-accounts">
          <b>Demo hesaplar</b>
          <span>Yönetici: admin@firma.com / Admin123!</span>
          <span>Personel: ayse@firma.com / Personel123!</span>
        </div>
      </form>
    </div>
  );
}
