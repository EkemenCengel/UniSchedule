import { useState } from 'react';
import { HiOutlineLockClosed } from 'react-icons/hi';
import authApi from '../api/authApi';
import PasswordStrengthMeter from '../components/common/PasswordStrengthMeter';
import { useToast } from '../components/common/Toast';
import { useLanguage } from '../context/LanguageContext';

export default function ChangePasswordPage() {
  const toast = useToast();
  const { t } = useLanguage();
  const [currentPassword, setCurrentPassword] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [submitting, setSubmitting] = useState(false);

  const passwordsMatch = newPassword === confirmPassword;
  const passwordStrong =
    newPassword.length >= 8 &&
    /[a-z]/.test(newPassword) &&
    /[A-Z]/.test(newPassword) &&
    /\d/.test(newPassword);
  const canSubmit = currentPassword && newPassword && passwordsMatch && passwordStrong && !submitting;

  const handleSubmit = async (e) => {
    e.preventDefault();
    if (!canSubmit) return;
    setSubmitting(true);
    try {
      await authApi.changePassword({ currentPassword, newPassword });
      toast.success(t('changePassword.success') || 'Şifre başarıyla değiştirildi.');
      setCurrentPassword('');
      setNewPassword('');
      setConfirmPassword('');
    } catch (error) {
      toast.error(error.friendlyMessage || t('changePassword.error') || 'Şifre değiştirilemedi.');
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="page-container animate-fade-in" style={{ maxWidth: 520 }}>
      <div className="page-header">
        <div>
          <h1 className="page-title">
            <HiOutlineLockClosed style={{ marginRight: 8, verticalAlign: 'middle' }} />
            {t('changePassword.title') || 'Şifre Değiştir'}
          </h1>
          <p className="page-subtitle">
            {t('changePassword.subtitle') || 'Mevcut şifrenizi doğrulayıp yeni bir şifre belirleyin.'}
          </p>
        </div>
      </div>

      <div className="card">
        <form onSubmit={handleSubmit} style={{ display: 'grid', gap: 'var(--space-4)' }}>
          <div className="form-group">
            <label className="form-label">{t('changePassword.current') || 'Mevcut Şifre'}</label>
            <input
              type="password"
              className="form-input"
              value={currentPassword}
              onChange={(e) => setCurrentPassword(e.target.value)}
              autoComplete="current-password"
              required
            />
          </div>

          <div className="form-group">
            <label className="form-label">{t('changePassword.new') || 'Yeni Şifre'}</label>
            <input
              type="password"
              className="form-input"
              value={newPassword}
              onChange={(e) => setNewPassword(e.target.value)}
              autoComplete="new-password"
              required
            />
            <PasswordStrengthMeter password={newPassword} />
          </div>

          <div className="form-group">
            <label className="form-label">{t('changePassword.confirm') || 'Yeni Şifre (Tekrar)'}</label>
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
              : (t('changePassword.submit') || 'Şifreyi Değiştir')}
          </button>
        </form>
      </div>
    </div>
  );
}
