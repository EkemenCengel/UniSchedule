import { useEffect, useState } from 'react';
import { HiOutlineShieldCheck, HiOutlineRefresh, HiOutlineFilter, HiOutlineDownload } from 'react-icons/hi';
import auditLogsApi from '../api/auditLogsApi';
import { useToast } from '../components/common/Toast';
import { useLanguage } from '../context/LanguageContext';

const SEVERITY_COLORS = {
  Info: { bg: 'var(--surface-muted)', fg: 'var(--text)' },
  Warning: { bg: '#fef3c7', fg: '#92400e' },
  Error: { bg: '#fee2e2', fg: '#991b1b' },
};

export default function AuditLogsPage() {
  const toast = useToast();
  const { t } = useLanguage();
  const [items, setItems] = useState([]);
  const [activityTypes, setActivityTypes] = useState([]);
  const [loading, setLoading] = useState(true);
  const [exporting, setExporting] = useState(false);
  const [filters, setFilters] = useState({
    activityType: '',
    severity: '',
    success: '',
    username: '',
    q: '',
    take: 200,
  });

  const fetchData = async () => {
    setLoading(true);
    try {
      const params = {};
      Object.entries(filters).forEach(([k, v]) => {
        if (v !== '' && v !== null && v !== undefined) params[k] = v;
      });
      const res = await auditLogsApi.getAll(params);
      setItems(res.data || []);
    } catch (error) {
      toast.error(error.friendlyMessage || (t('auditLogs.loadError') || 'Denetim kayıtları yüklenemedi.'));
    } finally {
      setLoading(false);
    }
  };

  const fetchTypes = async () => {
    try {
      const res = await auditLogsApi.getActivityTypes();
      setActivityTypes(res.data || []);
    } catch { /* yeterli */ }
  };

  const handleExportCsv = async () => {
    setExporting(true);
    try {
      // take parametresi hariç filtreleri gönder — export endpoint'in kendi cap'i (50000) var
      const params = {};
      Object.entries(filters).forEach(([k, v]) => {
        if (k === 'take') return;
        if (v !== '' && v !== null && v !== undefined) params[k] = v;
      });
      const res = await auditLogsApi.exportCsv(params);
      // Blob'u browser save dialog'una yönlendir
      const blob = new Blob([res.data], { type: 'text/csv;charset=utf-8' });
      const url = window.URL.createObjectURL(blob);
      const link = document.createElement('a');
      link.href = url;
      const ts = new Date().toISOString().replace(/[:.]/g, '-').slice(0, 19);
      link.download = `audit-logs-${ts}.csv`;
      document.body.appendChild(link);
      link.click();
      link.remove();
      window.URL.revokeObjectURL(url);
      toast.success(t('auditLogs.exportSuccess') || 'CSV indirildi.');
    } catch (error) {
      toast.error(error.friendlyMessage || (t('auditLogs.exportError') || 'CSV indirilemedi.'));
    } finally {
      setExporting(false);
    }
  };

  useEffect(() => {
    fetchTypes();
    fetchData();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  const formatDate = (iso) => {
    if (!iso) return '—';
    const d = new Date(iso);
    return d.toLocaleString('tr-TR', { dateStyle: 'short', timeStyle: 'medium' });
  };

  return (
    <div className="page-container animate-fade-in">
      <div className="page-header">
        <div>
          <h1 className="page-title">
            <HiOutlineShieldCheck style={{ marginRight: 8, verticalAlign: 'middle' }} />
            {t('auditLogs.title') || 'Denetim Kayıtları'}
          </h1>
          <p className="page-subtitle">
            {t('auditLogs.subtitle') || 'Sistemdeki güvenlik ve operasyonel olayların kaydı.'}
          </p>
        </div>
        <div className="page-actions">
          <button className="btn btn-secondary" onClick={handleExportCsv} disabled={exporting || loading}>
            <HiOutlineDownload /> {exporting ? (t('common.downloading') || 'İndiriliyor...') : (t('auditLogs.exportCsv') || 'CSV İndir')}
          </button>
          <button className="btn btn-secondary" onClick={fetchData} disabled={loading}>
            <HiOutlineRefresh /> {t('common.refresh') || 'Yenile'}
          </button>
        </div>
      </div>

      {/* Filter card */}
      <div className="card" style={{ marginBottom: 'var(--space-4)' }}>
        <div style={{ display: 'flex', alignItems: 'center', gap: 'var(--space-2)', marginBottom: 'var(--space-3)' }}>
          <HiOutlineFilter />
          <strong>{t('common.filter') || 'Filtre'}</strong>
        </div>
        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(180px, 1fr))', gap: 'var(--space-3)' }}>
          <div className="form-group">
            <label className="form-label">{t('auditLogs.activityType') || 'Olay Tipi'}</label>
            <select className="form-select" value={filters.activityType} onChange={(e) => setFilters({ ...filters, activityType: e.target.value })}>
              <option value="">{t('common.all') || 'Tümü'}</option>
              {activityTypes.map((tp) => <option key={tp} value={tp}>{tp}</option>)}
            </select>
          </div>
          <div className="form-group">
            <label className="form-label">{t('auditLogs.severity') || 'Önem'}</label>
            <select className="form-select" value={filters.severity} onChange={(e) => setFilters({ ...filters, severity: e.target.value })}>
              <option value="">{t('common.all') || 'Tümü'}</option>
              <option value="Info">{t('auditLogs.sevInfo') || 'Bilgi'}</option>
              <option value="Warning">{t('auditLogs.sevWarning') || 'Uyarı'}</option>
              <option value="Error">{t('auditLogs.sevError') || 'Hata'}</option>
            </select>
          </div>
          <div className="form-group">
            <label className="form-label">{t('auditLogs.success') || 'Sonuç'}</label>
            <select className="form-select" value={filters.success} onChange={(e) => setFilters({ ...filters, success: e.target.value })}>
              <option value="">{t('common.all') || 'Tümü'}</option>
              <option value="true">{t('common.yes') || 'Evet'}</option>
              <option value="false">{t('common.no') || 'Hayır'}</option>
            </select>
          </div>
          <div className="form-group">
            <label className="form-label">{t('auditLogs.username') || 'Kullanıcı'}</label>
            <input className="form-input" value={filters.username} onChange={(e) => setFilters({ ...filters, username: e.target.value })} placeholder="admin" />
          </div>
          <div className="form-group">
            <label className="form-label">{t('auditLogs.search') || 'Mesaj/içerik ara'}</label>
            <input className="form-input" value={filters.q} onChange={(e) => setFilters({ ...filters, q: e.target.value })} />
          </div>
          <div className="form-group" style={{ alignSelf: 'end' }}>
            <button className="btn btn-primary" onClick={fetchData} disabled={loading}>
              {t('common.apply') || 'Uygula'}
            </button>
          </div>
        </div>
      </div>

      {/* Sonuç tablosu */}
      <div className="card" style={{ overflowX: 'auto' }}>
        {loading ? (
          <div className="datatable-empty">{t('common.loading') || 'Yükleniyor...'}</div>
        ) : items.length === 0 ? (
          <div className="datatable-empty">{t('common.noRecords') || 'Kayıt bulunamadı'}</div>
        ) : (
          <table className="datatable" style={{ width: '100%', borderCollapse: 'collapse', fontSize: 13 }}>
            <thead>
              <tr>
                <th style={{ textAlign: 'left', padding: '8px 12px' }}>{t('auditLogs.time') || 'Zaman'}</th>
                <th style={{ textAlign: 'left', padding: '8px 12px' }}>{t('auditLogs.activityType') || 'Olay Tipi'}</th>
                <th style={{ textAlign: 'left', padding: '8px 12px' }}>{t('auditLogs.severity') || 'Önem'}</th>
                <th style={{ textAlign: 'left', padding: '8px 12px' }}>{t('auditLogs.success') || 'OK'}</th>
                <th style={{ textAlign: 'left', padding: '8px 12px' }}>{t('auditLogs.username') || 'Kullanıcı'}</th>
                <th style={{ textAlign: 'left', padding: '8px 12px' }}>{t('auditLogs.message') || 'Mesaj'}</th>
                <th style={{ textAlign: 'left', padding: '8px 12px' }}>IP</th>
              </tr>
            </thead>
            <tbody>
              {items.map((row) => {
                const sev = SEVERITY_COLORS[row.severity] || SEVERITY_COLORS.Info;
                return (
                  <tr key={row.id} style={{ borderBottom: '1px solid var(--border)' }}>
                    <td style={{ padding: '6px 12px', whiteSpace: 'nowrap' }}>{formatDate(row.createdAt)}</td>
                    <td style={{ padding: '6px 12px', whiteSpace: 'nowrap' }}><code style={{ fontSize: 12 }}>{row.activityType}</code></td>
                    <td style={{ padding: '6px 12px' }}>
                      <span style={{ padding: '2px 8px', borderRadius: 4, background: sev.bg, color: sev.fg, fontSize: 11, fontWeight: 600 }}>
                        {row.severity === 'Info' ? (t('auditLogs.sevInfo') || 'Bilgi') : row.severity === 'Warning' ? (t('auditLogs.sevWarning') || 'Uyarı') : row.severity === 'Error' ? (t('auditLogs.sevError') || 'Hata') : row.severity}
                      </span>
                    </td>
                    <td style={{ padding: '6px 12px', color: row.success ? 'var(--success-500)' : 'var(--error-500)' }}>
                      {row.success ? '✓' : '✗'}
                    </td>
                    <td style={{ padding: '6px 12px' }}>{row.username || '—'}</td>
                    <td style={{ padding: '6px 12px' }}>{row.message}</td>
                    <td style={{ padding: '6px 12px', whiteSpace: 'nowrap', fontFamily: 'monospace', fontSize: 11 }}>{row.ipAddress || '—'}</td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        )}
        <div style={{ marginTop: 'var(--space-2)', fontSize: 12, color: 'var(--text-muted)' }}>
          {items.length} {t('common.rows') || 'satır'} (son {filters.take})
        </div>
      </div>
    </div>
  );
}
