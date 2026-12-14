import { useEffect, useState } from 'react';
import constraintsApi from '../api/constraintsApi';
import semestersApi from '../api/semestersApi';
import { useToast } from '../components/common/Toast';
import { useLanguage } from '../context/LanguageContext';

const CATEGORY_KEYS = { Schedule: 'pages.constraints.catSchedule', Exam: 'pages.constraints.catExam', Proctor: 'pages.constraints.catProctor' };
const TYPE_COLORS = { Hard: 'var(--error-500)', Soft: 'var(--primary-500)' };

export default function ConstraintsPolicyPage() {
  const toast = useToast();
  const { t } = useLanguage();
  const [constraints, setConstraints] = useState([]);
  const [semesters, setSemesters] = useState([]);
  const [semesterId, setSemesterId] = useState('');
  const [settings, setSettings] = useState({ semesterId: 0, maxDailyHours: 8, lunchBreakStart: '12:00:00', lunchBreakEnd: '13:00:00', defaultSolveTimeout: 30 });
  const [editingWeight, setEditingWeight] = useState({});

  const load = async (selectedSemesterId) => {
    try {
      const [constraintsRes, settingsRes] = await Promise.all([
        constraintsApi.getAll(),
        constraintsApi.getSettings({ semesterId: selectedSemesterId }),
      ]);
      setConstraints(constraintsRes.data || []);
      setSettings(settingsRes.data || settings);
    } catch (error) {
      toast.error(error.friendlyMessage || t('pages.constraints.loadError'));
    }
  };

  useEffect(() => {
    const boot = async () => {
      try {
        const [allSemesters, activeSemester] = await Promise.all([
          semestersApi.getAll(),
          semestersApi.getActive(),
        ]);
        setSemesters(allSemesters.data || []);
        const activeId = activeSemester.data?.id;
        setSemesterId(String(activeId || ''));
        if (activeId) await load(activeId);
      } catch (error) {
        toast.error(error.friendlyMessage || t('pages.constraints.semesterLoadError'));
      }
    };
    boot();
  }, []);

  const saveSettings = async () => {
    try {
      await constraintsApi.updateSettings({ ...settings, semesterId: Number(semesterId) });
      toast.success(t('pages.constraints.settingsSaved'));
      await load(Number(semesterId));
    } catch (error) {
      toast.error(error.friendlyMessage || t('pages.constraints.settingsSaveError'));
    }
  };

  const toggleConstraint = async (constraint) => {
    try {
      await constraintsApi.update(constraint.id, {
        name: constraint.name,
        description: constraint.description,
        type: constraint.type,
        weight: constraint.weight,
        isActive: !constraint.isActive,
      });
      toast.success(t('pages.constraints.constraintUpdated'));
      await load(Number(semesterId));
    } catch (error) {
      toast.error(error.friendlyMessage || t('pages.constraints.constraintUpdateError'));
    }
  };

  const saveWeight = async (constraint) => {
    const newWeight = editingWeight[constraint.id];
    if (newWeight === undefined) return;
    try {
      await constraintsApi.update(constraint.id, {
        name: constraint.name,
        description: constraint.description,
        type: constraint.type,
        weight: Number(newWeight),
        isActive: constraint.isActive,
      });
      toast.success(t('pages.constraints.constraintUpdated'));
      setEditingWeight((prev) => { const n = { ...prev }; delete n[constraint.id]; return n; });
      await load(Number(semesterId));
    } catch (error) {
      toast.error(error.friendlyMessage || t('pages.constraints.constraintUpdateError'));
    }
  };

  // Group: { Schedule: { Hard: [...], Soft: [...] }, Exam: {...}, Proctor: {...} }
  const grouped = constraints.reduce((acc, c) => {
    const cat = c.category || 'Schedule';
    const typ = c.type || 'Hard';
    if (!acc[cat]) acc[cat] = {};
    if (!acc[cat][typ]) acc[cat][typ] = [];
    acc[cat][typ].push(c);
    return acc;
  }, {});

  return (
    <div className="page-container animate-fade-in">
      <div className="page-header">
        <div>
          <h1 className="page-title">{t('pages.constraints.title')}</h1>
          <p className="page-subtitle">{t('pages.constraints.subtitle')}</p>
        </div>
      </div>

      {/* Settings card */}
      <div className="card" style={{ marginBottom: 'var(--space-6)', display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(160px, 1fr))', gap: 'var(--space-4)' }}>
        <div className="form-group">
          <label className="form-label">{t('pages.constraints.semester')}</label>
          <select className="form-select" value={semesterId} onChange={(e) => { setSemesterId(e.target.value); load(Number(e.target.value)); }}>
            {semesters.map((s) => <option key={s.id} value={s.id}>{s.name}</option>)}
          </select>
        </div>
        <div className="form-group">
          <label className="form-label">{t('pages.constraints.maxDailyHours')}</label>
          <input className="form-input" type="number" value={settings.maxDailyHours || 0} onChange={(e) => setSettings((p) => ({ ...p, maxDailyHours: Number(e.target.value) }))} />
        </div>
        <div className="form-group">
          <label className="form-label">{t('pages.constraints.lunchStart')}</label>
          <input className="form-input" value={settings.lunchBreakStart || ''} onChange={(e) => setSettings((p) => ({ ...p, lunchBreakStart: e.target.value }))} />
        </div>
        <div className="form-group">
          <label className="form-label">{t('pages.constraints.lunchEnd')}</label>
          <input className="form-input" value={settings.lunchBreakEnd || ''} onChange={(e) => setSettings((p) => ({ ...p, lunchBreakEnd: e.target.value }))} />
        </div>
        <div className="form-group">
          <label className="form-label">{t('pages.constraints.solveTimeout')}</label>
          <input className="form-input" type="number" value={settings.defaultSolveTimeout || 0} onChange={(e) => setSettings((p) => ({ ...p, defaultSolveTimeout: Number(e.target.value) }))} />
        </div>
        <div className="form-group" style={{ alignSelf: 'end' }}>
          <button className="btn btn-primary" onClick={saveSettings}>{t('pages.constraints.saveSettings')}</button>
        </div>
      </div>

      {/* Constraints grouped by category */}
      {Object.entries(grouped).map(([category, byType]) => (
        <div key={category} className="card" style={{ marginBottom: 'var(--space-4)' }}>
          <h2 style={{ fontSize: 15, fontWeight: 600, marginBottom: 'var(--space-3)', color: 'var(--text-primary)' }}>
            {CATEGORY_KEYS[category] ? t(CATEGORY_KEYS[category]) : category}
          </h2>
          {Object.entries(byType).map(([type, items]) => (
            <div key={type} style={{ marginBottom: 'var(--space-3)' }}>
              <div style={{ fontSize: 12, fontWeight: 700, textTransform: 'uppercase', letterSpacing: '0.05em', color: TYPE_COLORS[type] || 'var(--text-secondary)', marginBottom: 'var(--space-2)' }}>
                {type === 'Hard' ? t('pages.constraints.typeHard') : t('pages.constraints.typeSoft')}
              </div>
              <div style={{ display: 'flex', flexDirection: 'column', gap: 'var(--space-2)' }}>
                {items.map((c) => (
                  <div
                    key={c.id}
                    className="constraint-row"
                    style={{
                      border: `1px solid ${c.isActive ? 'var(--border)' : 'var(--border-muted,var(--border))'}`,
                      borderLeft: `3px solid ${c.isActive ? (TYPE_COLORS[c.type] || 'var(--border)') : 'var(--text-muted)'}`,
                      background: c.isActive ? 'var(--surface)' : 'var(--surface-muted)',
                      opacity: c.isActive ? 1 : 0.6,
                    }}
                  >
                    <div className="constraint-row__info">
                      <div style={{ display: 'flex', alignItems: 'center', gap: 'var(--space-2)', flexWrap: 'wrap' }}>
                        <span style={{ fontFamily: 'monospace', fontSize: 11, background: 'var(--surface-muted)', padding: '2px 6px', borderRadius: 4, color: 'var(--text-secondary)' }}>
                          {c.code}
                        </span>
                        <strong style={{ fontSize: 14 }}>{c.name}</strong>
                        {c.isBuiltIn && (
                          <span style={{ fontSize: 10, background: 'var(--surface-muted)', color: 'var(--text-muted)', padding: '1px 5px', borderRadius: 4 }}>{t('pages.constraints.builtIn')}</span>
                        )}
                      </div>
                      <div style={{ fontSize: 12, color: 'var(--text-secondary)', marginTop: 2 }}>{c.description}</div>
                    </div>

                    <div className="constraint-row__weight">
                      <input
                        type="number"
                        min={1}
                        max={1000}
                        className="form-input"
                        style={{ width: 72, padding: '4px 6px', fontSize: 13, textAlign: 'center' }}
                        value={editingWeight[c.id] !== undefined ? editingWeight[c.id] : c.weight}
                        onChange={(e) => setEditingWeight((p) => ({ ...p, [c.id]: e.target.value }))}
                        onBlur={() => { if (editingWeight[c.id] !== undefined) saveWeight(c); }}
                        onKeyDown={(e) => { if (e.key === 'Enter') saveWeight(c); }}
                        title={t('pages.constraints.weightHint')}
                      />
                    </div>

                    <div className="constraint-row__scope" style={{ fontSize: 12, color: 'var(--text-secondary)' }}>{c.scope}</div>

                    <button
                      className={`btn btn-sm constraint-row__toggle ${c.isActive ? 'btn-primary' : 'btn-secondary'}`}
                      onClick={() => toggleConstraint(c)}
                      disabled={c.isBuiltIn && c.type === 'Hard'}
                      title={c.isBuiltIn && c.type === 'Hard' ? t('pages.constraints.builtInHardHint') : ''}
                    >
                      {c.isActive ? t('pages.constraints.active') : t('pages.constraints.inactive')}
                    </button>
                  </div>
                ))}
              </div>
            </div>
          ))}
        </div>
      ))}

      {constraints.length === 0 && (
        <div className="card" style={{ textAlign: 'center', color: 'var(--text-secondary)', padding: 'var(--space-8)' }}>
          {t('pages.constraints.empty')}
        </div>
      )}
    </div>
  );
}
