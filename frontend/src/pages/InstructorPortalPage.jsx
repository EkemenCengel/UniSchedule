import { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import {
  HiOutlineCalendar,
  HiOutlineMail,
  HiOutlineOfficeBuilding,
  HiOutlineClock,
  HiOutlineCheckCircle,
  HiOutlineViewGrid,
} from 'react-icons/hi';
import instructorsApi from '../api/instructorsApi';
import timeSlotsApi from '../api/timeSlotsApi';
import semestersApi from '../api/semestersApi';
import AvailabilityGrid from '../components/common/AvailabilityGrid';
import { useToast } from '../components/common/Toast';
import { useAuth } from '../context/AuthContext';
import { useLanguage } from '../context/LanguageContext';

const STATUS_LABELS = { Available: 'available', Unavailable: 'unavailable', Preferred: 'preferred' };
const STATUS_BY_INDEX = ['available', 'unavailable', 'preferred'];
const safeStatusKey = (s) => (typeof s === 'string'
  ? (STATUS_LABELS[s] || s.toLowerCase())
  : (STATUS_BY_INDEX[s] || 'available'));

export default function InstructorPortalPage() {
  const toast = useToast();
  const navigate = useNavigate();
  const { user } = useAuth();
  const { t, translateDayOfWeek } = useLanguage();

  const [instructor, setInstructor] = useState(null);
  const [availability, setAvailability] = useState([]);
  const [timeSlots, setTimeSlots] = useState([]);
  const [semesters, setSemesters] = useState([]);
  const [gridSemesterId, setGridSemesterId] = useState('');
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    if (!user?.instructorId) return;
    const load = async () => {
      try {
        const [instrRes, availRes, tsRes, semRes] = await Promise.all([
          instructorsApi.getById(user.instructorId),
          instructorsApi.getMyAvailability(),
          timeSlotsApi.getAll().catch(() => ({ data: [] })),
          semestersApi.getAll().catch(() => ({ data: [] })),
        ]);
        setInstructor(instrRes.data);
        setAvailability(availRes.data || []);
        setTimeSlots(tsRes.data || []);
        const sems = semRes.data || [];
        setSemesters(sems);
        const active = sems.find((s) => s.isActive);
        if (active) setGridSemesterId(String(active.id));
      } catch {
        toast.error(t('pages.beu.instructorPortal.loadError'));
      }
    };
    load();
  }, [user]);

  const saveAvailability = async () => {
    setSaving(true);
    try {
      await instructorsApi.updateMyAvailability(availability);
      toast.success(t('pages.beu.instructorPortal.saveSuccess'));
    } catch {
      toast.error(t('pages.beu.instructorPortal.saveError'));
    } finally {
      setSaving(false);
    }
  };

  if (!user?.instructorId) {
    return (
      <div className="page-container animate-fade-in">
        <div className="card">
          {t('pages.data.instructors.currentUserNotLinked') || 'Hesabınız bir öğretim elemanı kaydına bağlı değil.'}
        </div>
      </div>
    );
  }

  return (
    <div className="page-container animate-fade-in">
      <div className="page-header">
        <div>
          <h1 className="page-title">{t('pages.beu.instructorPortal.title')}</h1>
          <p className="page-subtitle">{t('pages.beu.instructorPortal.subtitle')}</p>
        </div>
        <div className="page-actions">
          <button className="btn btn-secondary" onClick={() => navigate('/schedule/view')}>
            <HiOutlineViewGrid /> {t('pages.beu.instructorPortal.viewSchedule')}
          </button>
        </div>
      </div>

      {/* Profile Card */}
      {instructor && (
        <div className="card" style={{ marginBottom: 'var(--space-6)' }}>
          <div style={{ display: 'flex', alignItems: 'center', gap: 'var(--space-5)', flexWrap: 'wrap' }}>
            {/* Avatar */}
            <div style={{
              width: 72,
              height: 72,
              borderRadius: '50%',
              background: 'linear-gradient(135deg, var(--primary-500), var(--primary-700))',
              color: '#fff',
              display: 'flex',
              alignItems: 'center',
              justifyContent: 'center',
              fontSize: '1.8rem',
              fontWeight: 700,
              flexShrink: 0,
            }}>
              {instructor.firstName?.[0]}{instructor.lastName?.[0]}
            </div>

            <div style={{ flex: 1 }}>
              <h2 style={{ margin: 0, fontSize: 'var(--font-xl)', fontWeight: 700, color: 'var(--text-primary)' }}>
                {instructor.fullName}
              </h2>
              <div style={{ display: 'flex', gap: 'var(--space-5)', marginTop: 'var(--space-3)', flexWrap: 'wrap' }}>
                <span style={{ display: 'flex', alignItems: 'center', gap: 'var(--space-1)', color: 'var(--text-secondary)', fontSize: 'var(--font-sm)' }}>
                  <HiOutlineMail /> {instructor.email}
                </span>
                <span style={{ display: 'flex', alignItems: 'center', gap: 'var(--space-1)', color: 'var(--text-secondary)', fontSize: 'var(--font-sm)' }}>
                  <HiOutlineOfficeBuilding /> {instructor.departmentName}
                </span>
                {instructor.maxWeeklyHours && (
                  <span style={{ display: 'flex', alignItems: 'center', gap: 'var(--space-1)', color: 'var(--text-secondary)', fontSize: 'var(--font-sm)' }}>
                    <HiOutlineClock /> {t('pages.beu.instructorPortal.maxHours')}: {instructor.maxWeeklyHours}
                  </span>
                )}
              </div>
            </div>
          </div>
        </div>
      )}

      {/* Availability Section */}
      <div className="card">
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 'var(--space-4)', flexWrap: 'wrap', gap: 'var(--space-3)' }}>
          <div>
            <h3 style={{ margin: 0, fontSize: 'var(--font-lg)', fontWeight: 600 }}>
              <HiOutlineCalendar style={{ marginRight: 'var(--space-2)', verticalAlign: 'middle' }} />
              {t('pages.beu.instructorPortal.availabilitySection')}
            </h3>
            <p style={{ margin: '4px 0 0', fontSize: 'var(--font-sm)', color: 'var(--text-secondary)' }}>
              {t('pages.beu.instructorPortal.availabilityHint')}
            </p>
          </div>
          <div style={{ display: 'flex', gap: 'var(--space-3)', alignItems: 'center' }}>
            <select
              className="form-select"
              style={{ maxWidth: 200 }}
              value={gridSemesterId}
              onChange={(e) => setGridSemesterId(e.target.value)}
            >
              <option value="">{t('common.semester')}</option>
              {semesters.map((s) => (
                <option key={s.id} value={s.id}>{s.name}</option>
              ))}
            </select>
            <button className="btn btn-primary" onClick={saveAvailability} disabled={saving}>
              <HiOutlineCheckCircle />
              {saving ? t('common.loading') : t('pages.beu.instructorPortal.saveAvailability')}
            </button>
          </div>
        </div>

        <AvailabilityGrid
          timeSlots={timeSlots}
          availability={availability}
          semesterId={gridSemesterId}
          onChange={setAvailability}
          translateDay={translateDayOfWeek}
          translateStatus={(s) => t(`common.${safeStatusKey(s)}`, {}, String(s))}
        />
      </div>
    </div>
  );
}
