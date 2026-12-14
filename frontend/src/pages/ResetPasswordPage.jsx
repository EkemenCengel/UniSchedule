import { useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import { HiOutlineLockClosed, HiOutlineArrowLeft } from 'react-icons/hi';
import authApi from '../api/authApi';
import PasswordStrengthMeter from '../components/common/PasswordStrengthMeter';
import { useToast } from '../components/common/Toast';
import { useLanguage } from '../context/LanguageContext';
import { isStrongPassword } from '../utils/validation';
import '../styles/auth.css';

export default function ResetPasswordPage() {
  const toast = useToast();
  const { t } = useLanguage();
  const navigate = useNavigate();
  const [params] = useSearchParams();
  const email = params.get('email') || '';
  const token = params.get('token') || '';

  const [newPassword, setNewPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [done, setDone] = useState(false);

  const hasValidLink = Boolean(email && token);
  const passwordsMatch = newPassword === confirmPassword;
  const passwordStrong = isStrongPassword(newPassword);
  const canSubmit = hasValidLink && newPassword && passwordsMatch && passwordStrong && !submitting;

  const handleSubmit = async (e) => {
    e.preventDefault();
    if (!canSubmit) return;
    setSubmitting(true);
    try {
      await authApi.resetPassword({ email, token, newPassword });
      setDone(true);
      toast.success(t('resetPassword.success') || 'Şifre sıfırlandı. Yeni şifrenizle giriş yapabilirsiniz.');
      setTimeout(() => navigate('/login'), 2000);
    } catch (error) {
      toast.error(error.friendlyMessage || t('resetPassword.error') || 'Şifre sıfırlanamadı.');
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="auth-container">
      <div className="auth-card" style={{ maxWidth: 440 }}>
        <h1 className="auth-title">UniSchedule</h1>
        <p className="auth-subtitle">
          <HiOutlineLockClosed style={{ marginRight: 6, verticalAlign: 'middle' }} />
          {t('resetPassword.title') || 'Şifre Sıfırla'}
        </p>

        {!hasValidLink ? (
          <div style={{ padding: 'var(--space-4)', background: 'var(--error-50, #fef2f2)', borderRadius: 8, marginTop: 'var(--space-4)', textAlign: 'center' }}>
            <p style={{ margin: 0, color: 'var(--error-700, #b91c1c)' }}>
              {t('resetPassword.missingToken') || 'Geçersiz veya eksik sıfırlama bağlantısı.'}
            </p>
            <Link to="/forgot-password" className="btn btn-primary" style={{ marginTop: 'var(--space-3)', display: 'inline-block' }}>
              {t('forgotPassword.submit') || 'Yeni bağlantı iste'}
            </Link>
          </div>
        ) : done ? (
          <div style={{ padding: 'var(--space-4)', background: 'var(--success-50, #f0fdf4)', borderRadius: 8, marginTop: 'var(--space-4)', textAlign: 'center' }}>
            <p style={{ margin: 0, color: 'var(--success-700, #15803d)' }}>
              {t('resetPassword.success') || 'Şifre sıfırlandı. Yeni şifrenizle giriş yapabilirsiniz.'}
            </p>
            <p style={{ margin: '8px 0 0 0', fontSize: 12, color: 'var(--text-muted)' }}>
              {t('resetPassword.redirecting') || 'Giriş sayfasına yönlendiriliyorsunuz...'}
            </p>
          </div>
        ) : (
          <form onSubmit={handleSubmit} style={{ display: 'grid', gap: 'var(--space-3)', marginTop: 'var(--space-4)' }}>
            <div className="form-group">
              <label className="form-label">{t('resetPassword.email') || 'Email'}</label>
              <input type="email" className="form-input" value={email} disabled readOnly />
            </div>

            <div className="form-group">
              <label className="form-label">{t('resetPassword.new') || 'Yeni Şifre'}</label>
              <input
                type="password"
                className="form-input"
                value={newPassword}
                onChange={(e) => setNewPassword(e.target.value)}
                autoComplete="new-password"
                required
                autoFocus
              />
              <PasswordStrengthMeter password={newPassword} />
            </div>

            <div className="form-group">
              <label className="form-label">{t('resetPassword.confirm') || 'Yeni Şifre (Tekrar)'}</label>
              <input
                type="password"
                className="form-input"
                value={confirmPassword}
                onChange={(e) => setConfirmPassword(e.target.value)}
                autoComplete="new-password"
                required
              />
              {confirmPassword && !passwordsMatch && (
                <span style={{ color: 'var(--error-500)', fontSize: 12, marginTop: 4 }}>
                  {t('changePassword.mismatch') || 'Şifreler eşleşmiyor.'}
                </span>
              )}
            </div>

            <button type="submit" className="btn btn-primary" disabled={!canSubmit}>
              {submitting
                ? (t('common.saving') || 'Kaydediliyor...')
                : (t('resetPassword.submit') || 'Şifreyi Sıfırla')}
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
