import { useState } from 'react';
import { Link } from 'react-router-dom';
import { HiOutlineMail, HiOutlineArrowLeft } from 'react-icons/hi';
import authApi from '../api/authApi';
import { useToast } from '../components/common/Toast';
import { useLanguage } from '../context/LanguageContext';
import '../styles/auth.css';

export default function ForgotPasswordPage() {
  const toast = useToast();
  const { t } = useLanguage();
  const [email, setEmail] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [sent, setSent] = useState(false);
  // SMTP yokken demo kolaylığı: backend yalnızca Development'ta sıfırlama bağlantısını döndürür.
  const [devLink, setDevLink] = useState(null);

  const handleSubmit = async (e) => {
    e.preventDefault();
    if (!email || submitting) return;
    setSubmitting(true);
    try {
      const res = await authApi.forgotPassword({ email });
      // Backend her durumda aynı generic mesajı döndürür (user enumeration koruması)
      setDevLink(res?.data?.devResetUrl || null);
      setSent(true);
      toast.success(t('forgotPassword.sentSuccess') || 'Eğer email kayıtlıysa, sıfırlama bağlantısı gönderildi.');
    } catch (error) {
      // Beklenmedik bir hata olsa bile generic davran
      toast.error(error.friendlyMessage || t('forgotPassword.error') || 'Bir hata oluştu.');
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="auth-container">
      <div className="auth-card" style={{ maxWidth: 440 }}>
        <h1 className="auth-title">UniSchedule</h1>
        <p className="auth-subtitle">
          {t('forgotPassword.title') || 'Şifremi Unuttum'}
        </p>

        {sent ? (
          <div style={{ padding: 'var(--space-4)', background: 'var(--success-50, #f0fdf4)', borderRadius: 8, marginTop: 'var(--space-4)' }}>
            <p style={{ margin: 0, fontSize: 14, color: 'var(--success-700, #15803d)' }}>
              {t('forgotPassword.sentSuccess') || 'Eğer email kayıtlıysa, sıfırlama bağlantısı gönderildi.'}
            </p>
            <p style={{ margin: '8px 0 0 0', fontSize: 12, color: 'var(--text-muted)' }}>
              {t('forgotPassword.checkInbox') || 'Posta kutunuzu kontrol edin. Bağlantı 30 dakika geçerlidir.'}
            </p>
            {devLink && (
              <a href={devLink} style={{ display: 'block', marginTop: 10, fontSize: 12, color: 'var(--primary-500)', wordBreak: 'break-all' }}>
                {t('forgotPassword.devLink') || 'Demo (geliştirme): sıfırlama bağlantısını aç →'}
              </a>
            )}
          </div>
        ) : (
          <form onSubmit={handleSubmit} style={{ display: 'grid', gap: 'var(--space-3)', marginTop: 'var(--space-4)' }}>
            <p style={{ margin: 0, fontSize: 13, color: 'var(--text-muted)' }}>
              {t('forgotPassword.instruction') || 'Hesabınıza bağlı email adresinizi girin. Şifre sıfırlama bağlantısı göndereceğiz.'}
            </p>
            <div className="form-group">
              <label className="form-label">
                <HiOutlineMail style={{ marginRight: 6, verticalAlign: 'middle' }} />
                {t('forgotPassword.email') || 'Email'}
              </label>
              <input
                type="email"
                className="form-input"
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                placeholder="user@example.com"
                autoComplete="email"
                required
                autoFocus
              />
            </div>
            <button type="submit" className="btn btn-primary" disabled={!email || submitting}>
              {submitting
                ? (t('common.saving') || 'Gönderiliyor...')
                : (t('forgotPassword.submit') || 'Sıfırlama Bağlantısı Gönder')}
            </button>
          </form>
        )}

        <div style={{ marginTop: 'var(--space-4)', textAlign: 'center', fontSize: 13 }}>
          <Link to="/login" style={{ color: 'var(--primary-500)', textDecoration: 'none' }}>
            <HiOutlineArrowLeft style={{ verticalAlign: 'middle', marginRight: 4 }} />
            {t('forgotPassword.backToLogin') || 'Giriş sayfasına dön'}
          </Link>
        </div>
      </div>
    </div>
  );
}
