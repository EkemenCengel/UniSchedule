import { useMemo } from 'react';
import { HiOutlineCheckCircle, HiOutlineXCircle } from 'react-icons/hi';
import './PasswordStrengthMeter.css';
import { useLanguage } from '../../context/LanguageContext';

/**
 * Backend'deki ASP.NET Core Identity kurallarını UI'da görselleştirir.
 * Kullanıcı yazdıkça her kural yeşile döner.
 *
 * Kurallar (Program.cs IdentityOptions):
 *  - RequiredLength = 8
 *  - RequireDigit = true
 *  - RequireLowercase = true
 *  - RequireUppercase = true
 *  - RequireNonAlphanumeric = false (özel karakter opsiyonel — bonus puan)
 */
export default function PasswordStrengthMeter({ password }) {
  const { t } = useLanguage();

  const rules = useMemo(() => {
    const p = password || '';
    return [
      { key: 'len', label: t('passwordStrength.minLength', { n: 8 }) || 'En az 8 karakter', ok: p.length >= 8 },
      { key: 'lower', label: t('passwordStrength.lowercase') || 'Bir küçük harf (a-z)', ok: /[a-z]/.test(p) },
      { key: 'upper', label: t('passwordStrength.uppercase') || 'Bir büyük harf (A-Z)', ok: /[A-Z]/.test(p) },
      { key: 'digit', label: t('passwordStrength.digit') || 'Bir rakam (0-9)', ok: /\d/.test(p) },
      { key: 'special', label: t('passwordStrength.specialBonus') || 'Bir özel karakter (önerilir)', ok: /[^A-Za-z0-9]/.test(p), optional: true },
    ];
  }, [password, t]);

  // Score: gereken 4 kural × 1 puan + opsiyonel 1 = max 5
  const required = rules.filter((r) => !r.optional);
  const passedRequired = required.filter((r) => r.ok).length;
  const passedAll = rules.filter((r) => r.ok).length;
  const score = passedAll; // 0..5

  const labels = [
    t('passwordStrength.strength.none') || '—',
    t('passwordStrength.strength.veryWeak') || 'Çok zayıf',
    t('passwordStrength.strength.weak') || 'Zayıf',
    t('passwordStrength.strength.medium') || 'Orta',
    t('passwordStrength.strength.good') || 'İyi',
    t('passwordStrength.strength.excellent') || 'Mükemmel',
  ];
  const colors = ['var(--text-muted)', 'var(--error-500)', 'var(--warning-500)', 'var(--warning-500)', 'var(--success-500)', 'var(--success-500)'];

  if (!password) return null;

  return (
    <div className="password-strength">
      <div className="password-strength__bar">
        {[1, 2, 3, 4, 5].map((i) => (
          <span
            key={i}
            className="password-strength__segment"
            style={{ background: i <= score ? colors[score] : 'var(--surface-muted)' }}
          />
        ))}
      </div>
      <div className="password-strength__label" style={{ color: colors[score] }}>
        {labels[score]}
      </div>
      <ul className="password-strength__rules">
        {rules.map((r) => (
          <li key={r.key} className={`password-strength__rule ${r.ok ? 'is-ok' : 'is-fail'}`}>
            {r.ok ? <HiOutlineCheckCircle /> : <HiOutlineXCircle />}
            <span>{r.label}{r.optional ? ` (${t('common.optional') || 'opsiyonel'})` : ''}</span>
          </li>
        ))}
      </ul>
    </div>
  );
}
