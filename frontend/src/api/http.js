import axios from 'axios';
import { navigateFallbackToLogin } from '../utils/authRedirect';

const http = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL || 'http://localhost:5024/api',
  timeout: 15000,
  headers: {
    'Content-Type': 'application/json',
  },
  // Dizi query parametrelerini ASP.NET Core'un List<T> model binding'inin
  // anladığı biçimde serialize et: `offeringIds=1&offeringIds=2` (köşeli parantezsiz,
  // tekrarlı anahtar). Axios varsayılanı `offeringIds[]=1` üretir ve bunu .NET bağlamaz.
  paramsSerializer: {
    serialize: (params) => {
      const sp = new URLSearchParams();
      Object.entries(params || {}).forEach(([key, value]) => {
        if (value === null || value === undefined || value === '') return;
        if (Array.isArray(value)) {
          value.forEach((item) => {
            if (item !== null && item !== undefined && item !== '') sp.append(key, item);
          });
        } else {
          sp.append(key, value);
        }
      });
      return sp.toString();
    },
  },
});

// Request interceptor — JWT token ileride buraya eklenecek
http.interceptors.request.use(
  (config) => {
    const token = localStorage.getItem('token');
    if (token) {
      config.headers.Authorization = `Bearer ${token}`;
    }
    return config;
  },
  (error) => Promise.reject(error)
);

// Response interceptor — hata yönetimi
http.interceptors.response.use(
  (response) => response,
  (error) => {
    // Backend response inconsistency: ApiExceptionMiddleware raw JsonSerializer
    // kullandığı için PascalCase yazıyor (Message, Errors). Controller BadRequest/NotFound
    // ise ASP.NET'in camelCase serializer'ını kullanıyor (message, errors).
    // Her iki durumda da kullanılabilir hale getir.
    const data = error.response?.data;
    let message =
      data?.message ||
      data?.Message ||
      data?.title ||
      data?.detail ||
      error.message ||
      'Bir hata oluştu';

    // FluentValidation'dan gelen 400 — { message: 'Validation failed.', errors: { Field: ['msg'] } }
    const errors = data?.errors || data?.Errors;
    if (errors && typeof errors === 'object') {
      const firstFieldErrors = Object.values(errors).flat().filter(Boolean);
      if (firstFieldErrors.length > 0) {
        // Genel "Validation failed" yerine asıl alan mesajını göster
        message = firstFieldErrors.slice(0, 3).join(' • ');
      }
    }

    // 401 — yetkisiz. Ancak zaten bir kimlik (auth) sayfasındaysak yönlendirme/yeniden-yükleme
    // YAPMA: aksi halde yanlış parola (login) gibi durumlarda tam sayfa reload, hata mesajını
    // (toast) kullanıcı görmeden siler ve giriş ekranı "kırık" görünür. (Kalite denetimi: AUTH-01)
    if (error.response?.status === 401) {
      const path = typeof window !== 'undefined' ? window.location.pathname : '';
      const onAuthPage = path.startsWith('/login') || path.startsWith('/forgot') || path.startsWith('/reset');
      if (!onAuthPage) {
        console.warn('Oturum sona erdi, yeniden giriş yapınız.');
        navigateFallbackToLogin();
      }
    }

    // 403 — daha kullanıcı dostu mesaj
    if (error.response?.status === 403 && (!data || !message || message === 'Bir hata oluştu')) {
      message = 'Bu işlem için yetkiniz yok.';
    }

    // 429 — rate limit
    if (error.response?.status === 429) {
      message = 'Çok fazla deneme yapıldı. Lütfen bir dakika bekleyip tekrar deneyin.';
    }

    return Promise.reject({ ...error, friendlyMessage: message });
  }
);

export default http;
