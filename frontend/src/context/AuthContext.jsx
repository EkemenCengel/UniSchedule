import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import authApi from '../api/authApi';

const STORAGE_KEY = 'token';
const AuthContext = createContext(null);

function decodeJwt(token) {
  try {
    const payload = token.split('.')[1];
    const json = atob(payload.replace(/-/g, '+').replace(/_/g, '/'));
    return JSON.parse(decodeURIComponent(escape(json)));
  } catch (error) {
    return null;
  }
}

export function AuthProvider({ children }) {
  const navigate = useNavigate();
  const [token, setToken] = useState(localStorage.getItem(STORAGE_KEY));
  const [user, setUser] = useState(null);
  const [loading, setLoading] = useState(true);

  const clearSession = useCallback(() => {
    localStorage.removeItem(STORAGE_KEY);
    setToken(null);
    setUser(null);
  }, []);

  useEffect(() => {
    const load = async () => {
      if (!token) {
        setUser(null);
        setLoading(false);
        return;
      }

      const payload = decodeJwt(token);
      const expiryMs = (payload?.exp || 0) * 1000;
      if (!payload || !expiryMs || Date.now() >= expiryMs) {
        clearSession();
        setLoading(false);
        return;
      }

      try {
        const res = await authApi.me();
        setUser({
          id: res.data.id,
          username: res.data.username,
          displayName: res.data.displayName,
          role: res.data.role,
          departmentId: res.data.departmentId,
          instructorId: res.data.instructorId,
          // Sweep #12 — Student rolü için
          studentId: res.data.studentId,
          studentGroupId: res.data.studentGroupId,
          studentNumber: res.data.studentNumber,
          exp: payload.exp,
        });
      } catch (error) {
        clearSession();
      } finally {
        setLoading(false);
      }
    };

    load();
  }, [token, clearSession]);

  useEffect(() => {
    if (!user?.exp) {
      return undefined;
    }

    const msUntilExpiry = user.exp * 1000 - Date.now();
    if (msUntilExpiry <= 0) {
      clearSession();
      navigate('/login', { replace: true });
      return undefined;
    }

    const timeout = setTimeout(() => {
      clearSession();
      navigate('/login', { replace: true });
    }, msUntilExpiry);

    return () => clearTimeout(timeout);
  }, [user, clearSession, navigate]);

  const login = async (username, password) => {
    const res = await authApi.login({ username, password });
    const accessToken = res.data.accessToken || res.data.AccessToken || res.data.access_token;
    let loggedUser = null;
    if (accessToken) {
      localStorage.setItem(STORAGE_KEY, accessToken);
      setToken(accessToken);
      if (res.data.user) {
        const payload = decodeJwt(accessToken);
        loggedUser = {
          ...res.data.user,
          exp: payload?.exp,
        };
        setUser(loggedUser);
      }
    }
    return loggedUser;
  };

  // Sweep #12 — Şifresiz öğrenci girişi (numara + bölüm + sınıf).
  // Backend response yapısı normal login ile aynı (LoginResponseContract).
  const studentLogin = async ({ studentNumber, departmentId, year }) => {
    const res = await authApi.studentLogin({ studentNumber, departmentId, year });
    const accessToken = res.data.accessToken || res.data.AccessToken || res.data.access_token;
    let loggedUser = null;
    if (accessToken) {
      localStorage.setItem(STORAGE_KEY, accessToken);
      setToken(accessToken);
      if (res.data.user) {
        const payload = decodeJwt(accessToken);
        loggedUser = {
          ...res.data.user,
          exp: payload?.exp,
        };
        setUser(loggedUser);
      }
    }
    return loggedUser;
  };

  const logout = () => {
    clearSession();
    navigate('/login', { replace: true });
  };

  const value = useMemo(
    () => ({ token, user, loading, isAuthenticated: !!token && !!user, login, studentLogin, logout, setUser }),
    [token, user, loading]
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used within AuthProvider');
  return ctx;
}
