import { useEffect, useMemo, useState } from 'react';
import { HiOutlineRefresh, HiOutlineShieldCheck } from 'react-icons/hi';
import examsApi from '../api/examsApi';
import DataTable from '../components/common/DataTable';
import { useToast } from '../components/common/Toast';
import { useLanguage } from '../context/LanguageContext';
import { formatDate } from '../utils/format';
import useTableSort from '../utils/useTableSort';

// Asistan/öğretim elemanının gözetmen olarak görevli olduğu sınavlar — uygulamanın
// standart DataTable biçiminde. Veri: GET /api/exams/proctors/me
// (alanlar: courseCode, courseName, examDate, startTime, endTime, roomCode, role).
export default function MyProctoringPage() {
  const toast = useToast();
  const { t } = useLanguage();
  const [duties, setDuties] = useState([]);
  const [loading, setLoading] = useState(true);

  const load = async () => {
    setLoading(true);
    try {
      const res = await examsApi.getMyProctorDuties();
      setDuties(res.data || []);
    } catch (error) {
      toast.error(error.friendlyMessage || t('common.loadError'));
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => { load(); }, []);

  // Tarih sütunu gün+saat olarak sıralanır; rol kendi değeriyle.
  const sortAccessors = useMemo(() => ({
    examDate: (row) => `${row.examDate || ''} ${row.startTime || ''}`,
  }), []);
  const { sorted, sortBy, sortDir, onSort } = useTableSort(duties, 'examDate', 'asc', sortAccessors);

  const chiefCount = useMemo(() => duties.filter((d) => d.role === 'Basgozetmen').length, [duties]);

  const roleBadge = (role) => {
    const chief = role === 'Basgozetmen';
    return (
      <span style={{
        padding: '2px 10px',
        borderRadius: '9999px',
        fontSize: 'var(--font-xs)',
        fontWeight: 600,
        background: chief ? 'rgba(217, 119, 6, 0.15)' : 'var(--bg-secondary)',
        color: chief ? '#d97706' : 'var(--text-secondary)',
        whiteSpace: 'nowrap',
      }}>
        {chief ? t('pages.examSchedule.chiefProctor', {}, 'Başgözetmen') : t('pages.myProctoring.proctor', {}, 'Gözetmen')}
      </span>
    );
  };

  const columns = [
    { key: 'examDate', label: t('pages.myProctoring.date', {}, 'Tarih'), sortable: true, render: (v) => formatDate(v) },
    { key: 'time', label: t('pages.myProctoring.time', {}, 'Saat'), render: (_, row) => `${String(row.startTime || '').slice(0, 5)} – ${String(row.endTime || '').slice(0, 5)}` },
    { key: 'courseCode', label: t('pages.myProctoring.course', {}, 'Ders'), sortable: true, render: (_, row) => `${row.courseCode || ''}${row.courseName ? ' — ' + row.courseName : ''}` },
    { key: 'roomCode', label: t('pages.myProctoring.room', {}, 'Salon'), sortable: true },
    { key: 'role', label: t('pages.myProctoring.role', {}, 'Görev'), sortable: true, render: (v) => roleBadge(v) },
  ];

  return (
    <div className="page-container animate-fade-in">
      <div className="page-header">
        <div>
          <h1 className="page-title">{t('pages.myProctoring.title', {}, 'Gözetmenliklerim')}</h1>
          <p className="page-subtitle">{t('pages.myProctoring.subtitle', {}, 'Gözetmen olarak görevli olduğunuz sınavlar')}</p>
        </div>
        <div className="page-actions">
          <button className="btn btn-secondary" onClick={load}><HiOutlineRefresh /> {t('common.refresh')}</button>
        </div>
      </div>

      <div className="card" style={{ marginBottom: 'var(--space-4)', display: 'flex', gap: 'var(--space-6)', flexWrap: 'wrap' }}>
        <div>
          <div className="form-hint">{t('pages.myProctoring.total', {}, 'Toplam görev')}</div>
          <div style={{ fontSize: 'var(--font-xl)', fontWeight: 700 }}>{duties.length}</div>
        </div>
        <div>
          <div className="form-hint" style={{ display: 'flex', alignItems: 'center', gap: 4 }}>
            <HiOutlineShieldCheck style={{ color: '#d97706' }} /> {t('pages.myProctoring.asChief', {}, 'Başgözetmen')}
          </div>
          <div style={{ fontSize: 'var(--font-xl)', fontWeight: 700, color: '#d97706' }}>{chiefCount}</div>
        </div>
      </div>

      <DataTable
        columns={columns}
        data={sorted}
        loading={loading}
        totalCount={sorted.length}
        pageSize={9999}
        sortBy={sortBy}
        sortDir={sortDir}
        onSort={onSort}
        emptyMessage={t('pages.myProctoring.empty', {}, 'Gözetmenlik göreviniz bulunmuyor.')}
      />
    </div>
  );
}
