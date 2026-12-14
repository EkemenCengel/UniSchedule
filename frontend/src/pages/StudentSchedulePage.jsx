import { useEffect, useState } from 'react';
import { HiOutlineCalendar, HiOutlineLogout, HiOutlineRefresh, HiOutlineViewGrid, HiOutlineViewList } from 'react-icons/hi';
import scheduleApi from '../api/scheduleApi';
import WeeklyGrid from '../components/common/WeeklyGrid';
import DataTable from '../components/common/DataTable';
import { useToast } from '../components/common/Toast';
import { useAuth } from '../context/AuthContext';
import { useLanguage } from '../context/LanguageContext';

/**
 * Sweep #12 — Öğrenci kendi grup schedule'ını görür.
 * Yetki: StudentPortal (Student rolü). Backend `/api/schedule/me` token'dan group ID'yi alır.
 * Read-only — drag-drop, edit, export yok (admin/instructor portallarında bunlar zaten var).
 */
export default function StudentSchedulePage() {
  const toast = useToast();
  const { user, logout } = useAuth();
  const { t, translateDayOfWeek } = useLanguage();
  const [view, setView] = useState(null);
  const [loading, setLoading] = useState(true);
  const [displayMode, setDisplayMode] = useState('grid');

  const fetchSchedule = async () => {
    setLoading(true);
    try {
      const res = await scheduleApi.getMine();
      setView(res.data);
    } catch (error) {
      toast.error(error.friendlyMessage || (t('studentSchedule.loadError') || 'Ders programı yüklenemedi.'));
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchSchedule();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  const columns = [
    { key: 'dayOfWeek', label: t('schedule.day') || 'Gün', render: (_, row) => translateDayOfWeek?.(row.dayOfWeek) || row.dayOfWeek },
    { key: 'timeRange', label: t('schedule.time') || 'Saat' },
    { key: 'courseCode', label: t('schedule.course') || 'Ders', render: (_, row) => `${row.courseCode} — ${row.courseName}` },
    { key: 'instructorName', label: t('schedule.instructor') || 'Hoca' },
    { key: 'roomCode', label: t('schedule.room') || 'Derslik' },
  ];

  return (
    <div className="page-container animate-fade-in" style={{ maxWidth: 1100, margin: '0 auto', padding: 'var(--space-4)' }}>
      <div className="page-header" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', flexWrap: 'wrap', gap: 'var(--space-2)' }}>
        <div>
          <h1 className="page-title">
            <HiOutlineCalendar style={{ marginRight: 8, verticalAlign: 'middle' }} />
            {t('studentSchedule.title') || 'Ders Programım'}
          </h1>
          <p className="page-subtitle">
            {user?.displayName || user?.studentNumber || t('studentSchedule.subtitle') || 'Öğrenci'}
            {user?.studentNumber ? ` — ${user.studentNumber}` : ''}
          </p>
        </div>
        <div className="page-actions" style={{ display: 'flex', gap: 'var(--space-2)' }}>
          <button
            className="btn btn-secondary"
            onClick={() => setDisplayMode(displayMode === 'grid' ? 'list' : 'grid')}
            title={displayMode === 'grid' ? (t('common.listView') || 'Liste') : (t('common.gridView') || 'Tablo')}
          >
            {displayMode === 'grid' ? <HiOutlineViewList /> : <HiOutlineViewGrid />}
          </button>
          <button className="btn btn-secondary" onClick={fetchSchedule} disabled={loading}>
            <HiOutlineRefresh /> {t('common.refresh') || 'Yenile'}
          </button>
          <button className="btn btn-secondary" onClick={logout}>
            <HiOutlineLogout /> {t('topbar.logout') || 'Çıkış'}
          </button>
        </div>
      </div>

      {loading ? (
        <div className="card" style={{ padding: 'var(--space-4)', textAlign: 'center' }}>
          {t('common.loading') || 'Yükleniyor...'}
        </div>
      ) : !view || (view.items?.length || 0) === 0 ? (
        <div className="card" style={{ padding: 'var(--space-4)', textAlign: 'center', color: 'var(--text-muted)' }}>
          {t('studentSchedule.empty') || 'Henüz size atanmış bir ders programı yok.'}
        </div>
      ) : displayMode === 'grid' ? (
        <div className="card" style={{ padding: 'var(--space-3)', overflowX: 'auto' }}>
          <WeeklyGrid
            items={view.items || []}
            timeSlots={[]}
            translateDay={translateDayOfWeek}
            editable={false}
          />
        </div>
      ) : (
        <div className="card">
          <DataTable columns={columns} data={view.items || []} totalCount={(view.items || []).length} />
        </div>
      )}
    </div>
  );
}
