import { useEffect, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { useToast } from '../components/common/Toast';
import { useAuth } from '../context/AuthContext';
import { useLanguage } from '../context/LanguageContext';
import authApi from '../api/authApi';
import { isNonEmpty } from '../utils/validation';
import '../styles/auth.css';

export default function LoginPage() {
  const toast = useToast();
  const { login, studentLogin } = useAuth();
  const { language, setLanguage, languages, t } = useLanguage();
  const navigate = useNavigate();

  // Sweep #12 — iki giriş modu: 'staff' (kullanıcı/şifre) ve 'student' (numara + bölüm + sınıf).
  // Sweep #15 fix (Bug 4): Mod localStorage'a persist ediliyor — 401 sonrası sayfa reload edilse
  // bile (logout veya hard-refresh) öğrenci kullanıcı tekrar Personel tab'ına düşmüyor.
  const [mode, setMode] = useState(() => {
    try {
      const saved = localStorage.getItem('login_mode');
      return saved === 'student' || saved === 'staff' ? saved : 'staff';
    } catch {
      return 'staff';
    }
  });
  const [form, setForm] = useState({ username: '', password: '' });
  const [studentForm, setStudentForm] = useState({ studentNumber: '', departmentId: '', year: '' });
  const [departments, setDepartments] = useState([]);
  const [loading, setLoading] = useState(false);

  // Mode değişince persist
  useEffect(() => {
    try { localStorage.setItem('login_mode', mode); } catch { /* localStorage devre dışı olabilir */ }
  }, [mode]);

  // Öğrenci moduna geçildiğinde bölüm listesini çek (cache'lenir, tek sefer)
  useEffect(() => {
    if (mode === 'student' && departments.length === 0) {
      authApi.studentLoginOptions()
        .then((res) => setDepartments(res.data?.departments || []))
        .catch(() => { /* sessizce; UI'da boş dropdown görür */ });
    }
  }, [mode, departments.length]);

  const handleStaffSubmit = async (e) => {
    e.preventDefault();
    // Öğrenci formuyla simetrik boş-alan kontrolü: boş bilgilerle sunucuya gidip gereksiz
    // istek + per-IP rate-limit kotası harcanmasın. (Kalite denetimi: AUTH-02)
    if (!isNonEmpty(form.username) || !isNonEmpty(form.password)) {
      toast.error(t('auth.fieldsRequired') || 'Kullanıcı adı ve şifre gereklidir.');
      return;
    }
    setLoading(true);
    try {
      const loggedUser = await login(form.username.trim(), form.password);
      toast.success(t('auth.loginSuccess'));
      // Rol bazlı ilk sayfa
      const role = loggedUser?.role;
      const landing = role === 'Assistant'
        ? '/assistant/portal'
        : role === 'Instructor'
          ? '/instructor/portal'
          : '/';
      navigate(landing, { replace: true });
    } catch (err) {
      toast.error(err?.friendlyMessage || t('auth.loginError'));
    } finally {
      setLoading(false);
    }
  };

  const handleStudentSubmit = async (e) => {
    e.preventDefault();
    if (!studentForm.studentNumber || !studentForm.departmentId || !studentForm.year) {
      toast.error(t('auth.studentFieldsRequired') || 'Numara, bölüm ve sınıf gereklidir.');
      return;
    }
    setLoading(true);
    try {
      const loggedUser = await studentLogin({
        studentNumber: studentForm.studentNumber.trim(),
        departmentId: Number(studentForm.departmentId),
        year: Number(studentForm.year),
      });
      toast.success(t('auth.loginSuccess'));
      // Öğrenci her zaman kendi schedule sayfasına yönlenir
      navigate('/student/schedule', { replace: true });
      // Sessizleşmesin diye loggedUser kullan
      void loggedUser;
    } catch (err) {
      toast.error(err?.friendlyMessage || t('auth.studentLoginError') || 'Numara, bölüm veya sınıf bilgisi hatalı.');
    } finally {
      setLoading(false);
    }
  };

  const tabBtnStyle = (active) => ({
    flex: 1,
    padding: '8px 12px',
    border: '1px solid var(--border)',
    background: active ? 'var(--primary-500)' : 'var(--surface)',
    color: active ? 'white' : 'var(--text)',
    cursor: 'pointer',
    fontWeight: active ? 600 : 500,
    fontSize: 14,
  });

  return (
    <div className="auth-container">
      <div className="auth-card animate-fade-in">
        <div className="auth-header">
          <div>
            <h1 className="auth-title">UniSchedule</h1>
            <p className="auth-subtitle">{t('auth.subtitle')}</p>
          </div>
          <select
            className="auth-language-select"
            value={language}
            onChange={(event) => setLanguage(event.target.value)}
            aria-label={t('topbar.language')}
          >
            {languages.map((item) => (
              <option key={item.code} value={item.code}>
                {item.label}
              </option>
            ))}
          </select>
        </div>

        {/* Mode tabs */}
        <div style={{ display: 'flex', marginBottom: 'var(--space-3)' }}>
          <button
            type="button"
            style={{ ...tabBtnStyle(mode === 'staff'), borderTopLeftRadius: 6, borderBottomLeftRadius: 6 }}
            onClick={() => setMode('staff')}
          >
            {t('auth.staffLogin') || 'Personel Girişi'}
          </button>
          <button
            type="button"
            style={{ ...tabBtnStyle(mode === 'student'), borderTopRightRadius: 6, borderBottomRightRadius: 6, borderLeft: 'none' }}
            onClick={() => setMode('student')}
          >
            {t('auth.studentLogin') || 'Öğrenci Girişi'}
          </button>
        </div>

        {mode === 'staff' ? (
          <form className="auth-form" onSubmit={handleStaffSubmit}>
            <label className="form-label">{t('auth.username')}</label>
            <input
              className="form-input"
              value={form.username}
              onChange={(e) => setForm({ ...form, username: e.target.value })}
              placeholder="admin"
              autoFocus
            />
            <label className="form-label">{t('auth.password')}</label>
            <input
              type="password"
              className="form-input"
              value={form.password}
              onChange={(e) => setForm({ ...form, password: e.target.value })}
              placeholder="••••••••"
            />
            <button className="btn btn-primary" type="submit" disabled={loading}>
              {loading ? t('auth.loggingIn') : t('auth.login')}
            </button>
            <div style={{ textAlign: 'center', marginTop: 'var(--space-3)', fontSize: 13 }}>
              <Link to="/forgot-password" style={{ color: 'var(--primary-500)', textDecoration: 'none' }}>
                {t('auth.forgotPassword') || 'Şifremi unuttum'}
              </Link>
            </div>
          </form>
        ) : (
          <form className="auth-form" onSubmit={handleStudentSubmit}>
            <label className="form-label">{t('auth.studentNumber') || 'Öğrenci Numarası'}</label>
            <input
              className="form-input"
              value={studentForm.studentNumber}
              onChange={(e) => setStudentForm({ ...studentForm, studentNumber: e.target.value })}
              placeholder="20210001"
              autoFocus
              maxLength={20}
            />
            <label className="form-label">{t('auth.department') || 'Bölüm'}</label>
            <select
              className="form-select"
              value={studentForm.departmentId}
              onChange={(e) => setStudentForm({ ...studentForm, departmentId: e.target.value })}
            >
              <option value="">{t('common.select') || 'Seçiniz...'}</option>
              {departments.map((d) => (
                <option key={d.id} value={d.id}>
                  {d.code} — {d.name}
                </option>
              ))}
            </select>
            <label className="form-label">{t('auth.classYear') || 'Sınıf'}</label>
            <select
              className="form-select"
              value={studentForm.year}
              onChange={(e) => setStudentForm({ ...studentForm, year: e.target.value })}
            >
              <option value="">{t('common.select') || 'Seçiniz...'}</option>
              {[1, 2, 3, 4, 5, 6, 7, 8].map((y) => (
                <option key={y} value={y}>{y}. {t('auth.classYear') || 'Sınıf'}</option>
              ))}
            </select>
            <button className="btn btn-primary" type="submit" disabled={loading} style={{ marginTop: 'var(--space-3)' }}>
              {loading ? (t('auth.loggingIn') || 'Giriş yapılıyor...') : (t('auth.login') || 'Giriş')}
            </button>
            <div style={{ textAlign: 'center', marginTop: 'var(--space-2)', fontSize: 12, color: 'var(--text-muted)' }}>
              {t('auth.studentLoginHint') || 'Öğrenci girişi şifresizdir. Numaranız + bölüm + sınıf doğru olmalıdır.'}
            </div>
          </form>
        )}
      </div>
    </div>
  );
}
