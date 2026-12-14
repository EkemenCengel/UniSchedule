import { useEffect, useMemo, useState } from 'react';
import { HiOutlineDownload, HiOutlineRefresh } from 'react-icons/hi';
import violationsApi from '../api/violationsApi';
import academicTermsApi from '../api/academicTermsApi';
import offeringsApi from '../api/offeringsApi';
import DataTable from '../components/common/DataTable';
import { useToast } from '../components/common/Toast';
import { useLanguage } from '../context/LanguageContext';
import { downloadBlob } from '../utils/download';

export default function ViolationsLogsPage() {
  const toast = useToast();
  const { t } = useLanguage();
  const [violations, setViolations] = useState([]);
  const [summary, setSummary] = useState(null);
  const [terms, setTerms] = useState([]);
  const [offerings, setOfferings] = useState([]);
  const [termId, setTermId] = useState('');
  const [typeFilter, setTypeFilter] = useState('');

  useEffect(() => {
    academicTermsApi.getAll()
      .then((res) => {
        const list = res.data || [];
        setTerms(list);
        const active = list.find((t) => t.isActive);
        if (active) setTermId(String(active.id));
      })
      .catch(() => {});
  }, []);

  useEffect(() => {
    offeringsApi.getAll().then((res) => setOfferings(res.data || [])).catch(() => {});
  }, []);

  const load = async () => {
    try {
      const params = {};
      if (termId) params.semesterId = termId;
      const [violationsRes, summaryRes] = await Promise.all([
        violationsApi.getAll(params),
        violationsApi.getSummary(params),
      ]);
      setViolations(violationsRes.data || []);
      setSummary(summaryRes.data || null);
    } catch (error) {
      toast.error(error.friendlyMessage || t('pages.violations.loadError'));
    }
  };

  useEffect(() => {
    load();
  }, [termId]);

  const exportCsv = async () => {
    try {
      const params = termId ? { semesterId: termId } : {};
      const res = await violationsApi.exportCsv(params);
      downloadBlob(res.data, 'violations.csv');
    } catch (error) {
      toast.error(error.friendlyMessage || t('pages.violations.exportError'));
    }
  };

  // offeringId -> insan-okunur etiket (ham ID gösterme yerine); offerings listesinden çözümlenir.
  const offeringLabel = useMemo(() => {
    const map = new Map();
    offerings.forEach((o) => {
      map.set(String(o.id), [o.courseCode, o.studentGroupCode].filter(Boolean).join(' - ') || o.courseName || '');
    });
    return map;
  }, [offerings]);

  const columns = [
    {
      key: 'type',
      label: t('pages.violations.type'),
      sortable: true,
      render: (v) => (
        <span className={`badge ${v === 'Hard' ? 'badge-error' : 'badge-warning'}`}>{v}</span>
      ),
    },
    { key: 'constraintName', label: t('pages.violations.constraint'), sortable: true },
    { key: 'description', label: t('pages.violations.description'), sortable: true },
    { key: 'penalty', label: t('pages.violations.penalty'), sortable: true },
    { key: 'offeringId', label: t('pages.violations.offering'), sortable: true, render: (v) => (v == null ? '—' : (offeringLabel.get(String(v)) || '—')) },
  ];

  const filtered = useMemo(
    () => (typeFilter ? violations.filter((v) => v.type === typeFilter) : violations),
    [violations, typeFilter],
  );

  return (
    <div className="page-container animate-fade-in">
      <div className="page-header">
        <div>
          <h1 className="page-title">{t('pages.violations.title')}</h1>
          <p className="page-subtitle">{t('pages.violations.subtitle')}</p>
        </div>
        <div className="page-actions">
          <button className="btn btn-ghost btn-sm" onClick={load}><HiOutlineRefresh /></button>
          <button className="btn btn-secondary" onClick={exportCsv}><HiOutlineDownload /> {t('pages.violations.exportCsv')}</button>
        </div>
      </div>

      {/* Filters */}
      <div className="card" style={{ marginBottom: 'var(--space-4)', display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(200px, 1fr))', gap: 'var(--space-4)' }}>
        <div className="form-group">
          <label className="form-label">{t('common.semester')}</label>
          <select className="form-select" value={termId} onChange={(e) => setTermId(e.target.value)}>
            <option value="">{t('pages.violations.allTerms')}</option>
            {terms.map((term) => (
              <option key={term.id} value={term.id}>{term.name}</option>
            ))}
          </select>
        </div>
        <div className="form-group">
          <label className="form-label">{t('pages.violations.type')}</label>
          <select className="form-select" value={typeFilter} onChange={(e) => setTypeFilter(e.target.value)}>
            <option value="">{t('pages.violations.allTypes')}</option>
            <option value="Hard">{t('pages.violations.hard')}</option>
            <option value="Soft">{t('pages.violations.soft')}</option>
          </select>
        </div>
      </div>

      {/* Summary */}
      {summary && (
        <div className="card" style={{ marginBottom: 'var(--space-6)', display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(160px, 1fr))', gap: 'var(--space-4)' }}>
          <div>
            <div style={{ fontSize: 'var(--font-xs)', color: 'var(--text-secondary)', fontWeight: 600, textTransform: 'uppercase' }}>{t('pages.violations.scheduleId')}</div>
            <div style={{ fontSize: 'var(--font-xl)', fontWeight: 700 }}>{summary.scheduleId ?? '—'}</div>
          </div>
          <div>
            <div style={{ fontSize: 'var(--font-xs)', color: 'var(--text-secondary)', fontWeight: 600, textTransform: 'uppercase' }}>{t('pages.violations.hardCount')}</div>
            <div style={{ fontSize: 'var(--font-xl)', fontWeight: 700, color: 'var(--error-500)' }}>{summary.hardCount ?? 0}</div>
          </div>
          <div>
            <div style={{ fontSize: 'var(--font-xs)', color: 'var(--text-secondary)', fontWeight: 600, textTransform: 'uppercase' }}>{t('pages.violations.softCount')}</div>
            <div style={{ fontSize: 'var(--font-xl)', fontWeight: 700, color: 'var(--warning-500)' }}>{summary.softCount ?? 0}</div>
          </div>
          <div>
            <div style={{ fontSize: 'var(--font-xs)', color: 'var(--text-secondary)', fontWeight: 600, textTransform: 'uppercase' }}>{t('pages.violations.softScore')}</div>
            <div style={{ fontSize: 'var(--font-xl)', fontWeight: 700 }}>{summary.softScore ?? 0}</div>
          </div>
          <div>
            <div style={{ fontSize: 'var(--font-xs)', color: 'var(--text-secondary)', fontWeight: 600, textTransform: 'uppercase' }}>{t('pages.violations.topConstraint')}</div>
            <div style={{ fontSize: 'var(--font-sm)', fontWeight: 500 }}>{summary.topConstraint || t('pages.violations.none')}</div>
          </div>
        </div>
      )}

      <DataTable columns={columns} data={filtered} totalCount={filtered.length} />
    </div>
  );
}
