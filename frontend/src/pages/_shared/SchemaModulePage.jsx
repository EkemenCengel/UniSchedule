import { HiOutlineArrowRight, HiOutlineCube, HiOutlineSparkles } from 'react-icons/hi';
import { useLanguage } from '../../context/LanguageContext';

export default function SchemaModulePage({
  badge,
  title,
  subtitle,
  overview,
  statusValue,
  scopeValue,
  modelItems = [],
  nextStep,
  accent = '#0f766e',
}) {
  const { t } = useLanguage();
  const accentBorder = `${accent}55`;
  const accentSoft = `${accent}14`;

  return (
    <div className="page-container animate-fade-in">
      <div
        className="card"
        style={{
          marginBottom: 'var(--space-6)',
          borderLeft: `6px solid ${accent}`,
          background: `linear-gradient(135deg, ${accentSoft}, var(--card-bg))`,
        }}
      >
        <div style={{ display: 'grid', gap: 'var(--space-3)' }}>
          <div
            style={{
              display: 'inline-flex',
              alignItems: 'center',
              gap: 'var(--space-2)',
              width: 'fit-content',
              padding: '0.35rem 0.8rem',
              borderRadius: '999px',
              border: `1px solid ${accentBorder}`,
              background: accentSoft,
              color: 'var(--text-primary)',
              fontWeight: 700,
              letterSpacing: '0.02em',
            }}
          >
            <HiOutlineSparkles />
            <span>{badge}</span>
          </div>

          <div style={{ display: 'grid', gap: 'var(--space-2)' }}>
            <h1 className="page-title" style={{ margin: 0 }}>
              {title}
            </h1>
            <p className="page-subtitle" style={{ margin: 0, maxWidth: 960 }}>
              {subtitle}
            </p>
            <p style={{ margin: 0, color: 'var(--text-secondary)', maxWidth: 980, lineHeight: 1.7 }}>
              {overview}
            </p>
          </div>
        </div>
      </div>

      <div style={{ display: 'grid', gridTemplateColumns: '1.2fr 0.8fr', gap: 'var(--space-6)', marginBottom: 'var(--space-6)' }}>
        <div className="card" style={{ display: 'grid', gap: 'var(--space-4)' }}>
          <div style={{ display: 'flex', alignItems: 'center', gap: 'var(--space-2)' }}>
            <HiOutlineCube style={{ color: accent, fontSize: 22 }} />
            <h2 className="page-title" style={{ fontSize: 22, margin: 0 }}>
              {t('schemaShell.modelSurface')}
            </h2>
          </div>
          <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(220px, 1fr))', gap: 'var(--space-3)' }}>
            {modelItems.map((item) => (
              <div
                key={`${item.label}-${item.value}`}
                style={{
                  padding: 'var(--space-4)',
                  borderRadius: 'var(--radius-lg)',
                  border: '1px solid var(--border-color)',
                  background: 'var(--surface-2)',
                  display: 'grid',
                  gap: 'var(--space-2)',
                }}
              >
                <span style={{ fontSize: 12, textTransform: 'uppercase', letterSpacing: '0.08em', color: 'var(--text-secondary)' }}>
                  {item.label}
                </span>
                <strong style={{ fontSize: 18 }}>{item.value}</strong>
                <span style={{ color: 'var(--text-secondary)', lineHeight: 1.6 }}>{item.description}</span>
              </div>
            ))}
          </div>
        </div>

        <div className="card" style={{ display: 'grid', gap: 'var(--space-4)' }}>
          <div style={{ display: 'grid', gap: 'var(--space-3)' }}>
            <div>
              <div style={{ color: 'var(--text-secondary)', fontSize: 13, textTransform: 'uppercase', letterSpacing: '0.08em' }}>
                {t('schemaShell.status')}
              </div>
              <div style={{ fontSize: 22, fontWeight: 700, marginTop: 4 }}>{statusValue}</div>
            </div>
            <div>
              <div style={{ color: 'var(--text-secondary)', fontSize: 13, textTransform: 'uppercase', letterSpacing: '0.08em' }}>
                {t('schemaShell.scope')}
              </div>
              <div style={{ fontSize: 18, fontWeight: 600, marginTop: 4 }}>{scopeValue}</div>
            </div>
          </div>
          <div
            style={{
              padding: 'var(--space-4)',
              borderRadius: 'var(--radius-lg)',
              border: `1px dashed ${accentBorder}`,
              background: accentSoft,
              display: 'grid',
              gap: 'var(--space-3)',
            }}
          >
            <div style={{ display: 'flex', alignItems: 'center', gap: 'var(--space-2)' }}>
              <HiOutlineArrowRight style={{ color: accent, fontSize: 18 }} />
              <strong>{t('schemaShell.nextStep')}</strong>
            </div>
            <p style={{ margin: 0, color: 'var(--text-secondary)', lineHeight: 1.65 }}>{nextStep}</p>
          </div>
        </div>
      </div>
    </div>
  );
}
