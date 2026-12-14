import http from './http';
import ENDPOINTS from './endpoints';

const authApi = {
  login: (data) => http.post(ENDPOINTS.AUTH_LOGIN, data),
  // Sweep #12 — Şifresiz öğrenci girişi (numara + bölüm + sınıf)
  studentLogin: (data) => http.post(ENDPOINTS.AUTH_STUDENT_LOGIN, data),
  // Sweep #12 — Login formu için bölüm listesi (anonim erişim)
  studentLoginOptions: () => http.get(ENDPOINTS.AUTH_STUDENT_LOGIN_OPTIONS),
  me: () => http.get(ENDPOINTS.AUTH_ME),
  changePassword: (data) => http.post(ENDPOINTS.AUTH_CHANGE_PASSWORD, data),
  forgotPassword: (data) => http.post(ENDPOINTS.AUTH_FORGOT_PASSWORD, data),
  resetPassword: (data) => http.post(ENDPOINTS.AUTH_RESET_PASSWORD, data),
};

export default authApi;
