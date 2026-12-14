import { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import {
  HiOutlineCalendar,
  HiOutlineMail,
  HiOutlineOfficeBuilding,
  HiOutlineClock,
  HiOutlineCheckCircle,
  HiOutlineViewGrid,
  HiOutlineShieldCheck,
  HiOutlineAcademicCap,
  HiOutlineBeaker,
} from 'react-icons/hi';
import instructorsApi from '../api/instructorsApi';
import timeSlotsApi from '../api/timeSlotsApi';
import semestersApi from '../api/semestersApi';
import examsApi from '../api/examsApi';
import { formatDate } from '../utils/format';
import AvailabilityGrid from '../components/common/AvailabilityGrid';
import { useToast } from '../components/common/Toast';
import { useAuth } from '../context/AuthContext';
import { useLanguage } from '../context/LanguageContext';

const STATUS_LABELS = { Available: 'available', Unavailable: 'unavailable', Preferred: 'preferred' };
const STATUS_BY_INDEX = ['available', 'unavailable', 'preferred'];
const safeStatusKey = (s) => (typeof s === 'string'
  ? (STATUS_LABELS[s] || s.toLowerCase())
  : (STATUS_BY_INDEX[s] || 'available'));

export default function AssistantPortalPage() {
  const toast = useToast();
  const navigate = useNavigate();
  const { user } = useAuth();
  const { t, translateDayOfWeek } = useLanguage();

  const [assistant, setAssistant] = useState(null);
  const [availability, setAvailability] = useState([]);
  const [timeSlots, setTimeSlots] = useState([]);
  const [semesters, setSemesters] = useState([]);
  const [gridSemesterId, setGridSemesterId] = useState('');
  const [saving, setSaving] = useState(false);
  // PORTAL-01: Gözetmenlik görevleri artık /api/exams/proctors/me ucundan canlı gelir.
  // (Lab görevleri için backend kavramı yok; ileride eklenince bağlanacak.)
  const [proctoringDuties, setProctoringDuties] = useState([]);
  const [labDuties] = useState([]);

  useEffect(() => {
    if (!user?.instructorId) return;
    const load = async () => {
      try {
        const [instrRes, availRes, tsRes, semRes, proctorRes] = await Promise.all([
          instructorsApi.getById(user.instructorId),
          instructorsApi.getMyAvailability(),
          timeSlotsApi.getAll().catch(() => ({ data: [] })),
          semestersApi.getAll().catch(() => ({ data: [] })),
          examsApi.getMyProctorDuties().catch(() => ({ data: [] })),
        ]);
        setAssistant(instrRes.data);
        setAvailability(availRes.data || []);
        setTimeSlots(tsRes.data || []);
        setProctoringDuties(proctorRes.data || []);
        const sems = semRes.data || [];
        setSemesters(sems);
        const active = sems.find((s) => s.isActive);
        if (active) setGridSemesterId(String(active.id));
      } catch {
        toast.error(t('pages.beu.assistantPortal.loadError'));
      }
    };
    load();
  }, [user]);

  const saveAvailability = async () => {
    setSaving(true);
    try {
      await instructorsApi.updateMyAvailability(availability);
      toast.success(t('pages.beu.assistantPortal.saveSuccess'));
    } catch {
      toast.error(t('pages.beu.assistantPortal.saveError'));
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
          <h1 className="page-title">{t('pages.beu.assistantPortal.title')}</h1>
          <p className="page-subtitle">{t('pages.beu.assistantPortal.subtitle')}</p>
        </div>
        <div className="page-actions">
          <button className="btn btn-secondary" onClick={() => navigate('/schedule/view')}>
            <HiOutlineViewGrid /> {t('pages.beu.assistantPortal.viewSchedule')}
          </button>
        </div>
      </div>

      {/* Profile Card — asistan rozeti ile farklılaştırılmış */}
      {assistant && (
        <div className="card" style={{ marginBottom: 'var(--space-6)', borderLeft: '4px solid var(--warning-500, #f59e0b)' }}>
          <div style={{ display: 'flex', alignItems: 'center', gap: 'var(--space-5)', flexWrap: 'wrap' }}>
            {/* Avatar */}
            <div style={{
              width: 72,
              height: 72,
              borderRadius: '50%',
              background: 'linear-gradient(135deg, #f59e0b, #d97706)',
              color: '#fff',
              display: 'flex',
              alignItems: 'center',
              justifyContent: 'center',
              fontSize: '1.8rem',
              fontWeight: 700,
              flexShrink: 0,
            }}>
              {assistant.firstName?.[0]}{assistant.lastName?.[0]}
            </div>

            <div style={{ flex: 1 }}>
              <div style={{ display: 'flex', alignItems: 'center', gap: 'var(--space-2)', flexWrap: 'wrap' }}>
                <h2 style={{ margin: 0, fontSize: 'var(--font-xl)', fontWeight: 700, color: 'var(--text-primary)' }}>
                  {assistant.fullName}
                </h2>
                <span style={{
                  padding: '2px 10px',
                  borderRadius: '9999px',
                  background: 'rgba(245, 158, 11, 0.15)',
                  color: '#d97706',
                  fontSize: 'var(--font-xs)',
                  fontWeight: 600,
                  textTransform: 'uppercase',
                  letterSpacing: '0.05em',
                }}>
                  <HiOutlineAcademicCap style={{ display: 'inline', verticalAlign: 'middle', marginRight: 4 }} />
                  {t('roles.Assistant', {}, 'Asistan')}
                </span>
              </div>
              <div style={{ display: 'flex', gap: 'var(--space-5)', marginTop: 'var(--space-3)', flexWrap: 'wrap' }}>
                <span style={{ display: 'flex', alignItems: 'center', gap: 'var(--space-1)', color: 'var(--text-secondary)', fontSize: 'var(--font-sm)' }}>
                  <HiOutlineMail /> {assistant.email}
                </span>
                <span style={{ display: 'flex', alignItems: 'center', gap: 'var(--space-1)', color: 'var(--text-secondary)', fontSize: 'var(--font-sm)' }}>
                  <HiOutlineOfficeBuilding /> {assistant.departmentName}
                </span>
                {assistant.maxWeeklyHours && (
                  <span style={{ display: 'flex', alignItems: 'center', gap: 'var(--space-1)', color: 'var(--text-secondary)', fontSize: 'var(--font-sm)' }}>
                    <HiOutlineClock /> {t('pages.beu.assistantPortal.maxHours')}: {assistant.maxWeeklyHours}
                  </span>
                )}
                {assistant.canProctor && (
                  <span style={{ display: 'flex', alignItems: 'center', gap: 'var(--space-1)', color: 'var(--success-600, #16a34a)', fontSize: 'var(--font-sm)', fontWeight: 600 }}>
                    <HiOutlineShieldCheck /> {t('pages.beu.assistantPortal.canProctor')}
                  </span>
                )}
              </div>
            </div>
          </div>
        </div>
      )}

      {/* Duty cards — asistana özel: gözetmenlik & lab */}
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(320px, 1fr))', gap: 'var(--space-4)', marginBottom: 'var(--space-6)' }}>
        <div className="card">
          <h3 style={{ margin: 0, fontSize: 'var(--font-md)', fontWeight: 600, display: 'flex', alignItems: 'center', gap: 'var(--space-2)' }}>
            <HiOutlineShieldCheck style={{ color: '#d97706' }} />
            {t('pages.beu.assistantPortal.proctoringTitle')}
          </h3>
          <p style={{ fontSize: 'var(--font-sm)', color: 'var(--text-secondary)', margin: '6px 0 var(--space-3)' }}>
            {t('pages.beu.assistantPortal.proctoringHint')}
          </p>
          {proctoringDuties.length === 0 ? (
            <div style={{ padding: 'var(--space-4)', textAlign: 'center', color: 'var(--text-muted)', fontSize: 'var(--font-sm)', fontStyle: 'italic' }}>
              {t('pages.beu.assistantPortal.noProctoringDuties')}
            </div>
          ) : (
            <ul style={{ listStyle: 'none', padding: 0, margin: 0 }}>
              {proctoringDuties.map((d) => (
                <li key={d.id} style={{ padding: 'var(--space-2)', border: '1px solid var(--border-color)', borderRadius: 'var(--radius-md)', marginBottom: 'var(--space-2)', fontSize: 'var(--font-sm)' }}>
                  <strong>{d.courseCode}</strong> — {formatDate(d.examDate)} · {d.startTime?.slice(0, 5)}–{d.endTime?.slice(0, 5)} · {d.roomCode}
                  {d.role === 'Basgozetmen' && <span style={{ marginLeft: 6, color: '#d97706', fontWeight: 600 }}>({t('pages.examSchedule.chiefProctor', {}, 'Başgözetmen')})</span>}
                </li>
              ))}
            </ul>
          )}
        </div>

        <div className="card">
          <h3 style={{ margin: 0, fontSize: 'var(--font-md)', fontWeight: 600, display: 'flex', alignItems: 'center', gap: 'var(--space-2)' }}>
            <HiOutlineBeaker style={{ color: '#0ea5e9' }} />
            {t('pages.beu.assistantPortal.labDutiesTitle')}
          </h3>
          <p style={{ fontSize: 'var(--font-sm)', color: 'var(--text-secondary)', margin: '6px 0 var(--space-3)' }}>
            {t('pages.beu.assistantPortal.labDutiesHint')}
          </p>
          {labDuties.length === 0 ? (
            <div style={{ padding: 'var(--space-4)', textAlign: 'center', color: 'var(--text-muted)', fontSize: 'var(--font-sm)', fontStyle: 'italic' }}>
              {t('pages.beu.assistantPortal.noLabDuties')}
            </div>
          ) : (
            <ul style={{ listStyle: 'none', padding: 0, margin: 0 }}>
              {labDuties.map((d) => (
                <li key={d.id}>{d.courseName} — {d.day} {d.time}</li>
              ))}
            </ul>
          )}
        </div>
      </div>

      {/* Availability Section */}
      <div className="card">
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 'var(--space-4)', flexWrap: 'wrap', gap: 'var(--space-3)' }}>
          <div>
            <h3 style={{ margin: 0, fontSize: 'var(--font-lg)', fontWeight: 600 }}>
              <HiOutlineCalendar style={{ marginRight: 'var(--space-2)', verticalAlign: 'middle' }} />
              {t('pages.beu.assistantPortal.availabilitySection')}
            </h3>
            <p style={{ margin: '4px 0 0', fontSize: 'var(--font-sm)', color: 'var(--text-secondary)' }}>
              {t('pages.beu.assistantPortal.availabilityHint')}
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
              {saving ? t('common.loading') : t('pages.beu.assistantPortal.saveAvailability')}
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
