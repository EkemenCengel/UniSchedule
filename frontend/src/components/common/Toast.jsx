import { createContext, useContext, useState, useCallback } from 'react';
import {
  HiOutlineCheckCircle,
  HiOutlineExclamation,
  HiOutlineInformationCircle,
  HiOutlineXCircle,
  HiOutlineX,
} from 'react-icons/hi';
import './Toast.css';

const ToastContext = createContext(null);

let toastId = 0;
// Module-level dedup map — ToastProvider birden fazla kez mount edilse bile
// (StrictMode/HMR) tek bir kayıt tutulur. Aynı (type, message) 500ms içinde
// 2 kez gelirse 2.si atlanır.
const recentToasts = new Map();

export function ToastProvider({ children }) {
  const [toasts, setToasts] = useState([]);

  const addToast = useCallback((message, type = 'info', duration = 5000) => {
    // Module-level dedup (recentToasts): aynı (type, message) 500ms içinde 2 kez gelirse atla
    const key = `${type}::${message}`;
    const now = Date.now();
    const last = recentToasts.get(key);
    if (last && now - last < 500) {
      return;
    }
    recentToasts.set(key, now);
    // Eski entry temizlik (memory)
    for (const [k, ts] of recentToasts) {
      if (now - ts > 5000) recentToasts.delete(k);
    }

    const id = ++toastId;
    // Idempotent functional updater: React 18 StrictMode dev'de setState callback'leri
    // 2 kez çalıştırıyor (race condition tespiti için). Aynı ID'yi 2 kez append etmemek
    // için var olup olmadığını kontrol et.
    setToasts((prev) => (prev.some((t) => t.id === id) ? prev : [...prev, { id, message, type }]));
    if (duration > 0) {
      setTimeout(() => removeToast(id), duration);
    }
  }, []);

  const removeToast = useCallback((id) => {
    setToasts((prev) => prev.filter((t) => t.id !== id));
  }, []);

  const toast = {
    success: (msg) => addToast(msg, 'success'),
    error: (msg) => addToast(msg, 'error'),
    warning: (msg) => addToast(msg, 'warning'),
    info: (msg) => addToast(msg, 'info'),
  };

  const icons = {
    success: <HiOutlineCheckCircle />,
    error: <HiOutlineXCircle />,
    warning: <HiOutlineExclamation />,
    info: <HiOutlineInformationCircle />,
  };

  return (
    <ToastContext.Provider value={toast}>
      {children}
      <div className="toast-container">
        {toasts.map((t) => (
          <div key={t.id} className={`toast toast--${t.type}`}>
            <span className="toast__icon">{icons[t.type]}</span>
            <span className="toast__message">{t.message}</span>
            <button className="toast__close" onClick={() => removeToast(t.id)}>
              <HiOutlineX />
            </button>
          </div>
        ))}
      </div>
    </ToastContext.Provider>
  );
}

export function useToast() {
  const context = useContext(ToastContext);
  if (!context) throw new Error('useToast must be used within ToastProvider');
  return context;
}
