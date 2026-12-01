import type { LoginResponse, UserInfo } from './types';

// Giriş bilgisini (token + kullanıcı) tarayıcıda saklar.
// localStorage: sayfa yenilense de kaybolmaz, "Çıkış" deyince silinir.
// Not: Gerçek ürünlerde token'ı daha güvenli saklamak için httpOnly cookie de tercih edilir.

const TOKEN_KEY = 'pt_token';
const USER_KEY = 'pt_user';

export function saveLogin(data: LoginResponse) {
  localStorage.setItem(TOKEN_KEY, data.token);
  localStorage.setItem(USER_KEY, JSON.stringify(data.user));
}

export function getToken(): string | null {
  return localStorage.getItem(TOKEN_KEY);
}

export function getSavedUser(): UserInfo | null {
  const raw = localStorage.getItem(USER_KEY);
  if (!raw) return null;
  try {
    return JSON.parse(raw) as UserInfo;
  } catch {
    return null;
  }
}

export function clearLogin() {
  localStorage.removeItem(TOKEN_KEY);
  localStorage.removeItem(USER_KEY);
}

// Token geçersiz / süresi dolmuşsa API 401 döner; uygulamaya "oturum bitti" haberi verir
export const AUTH_EXPIRED_EVENT = 'auth-expired';
