import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  HiOutlineAcademicCap,
  HiOutlineBookOpen,
  HiOutlineUserGroup,
  HiOutlineOfficeBuilding,
  HiOutlineClipboardList,
  HiOutlineCheck,
  HiOutlineArrowRight,
} from 'react-icons/hi';
import reportsApi from '../api/reportsApi';
import examsApi from '../api/examsApi';
import { useToast } from '../components/common/Toast';
import { useAuth } from '../context/AuthContext';
import { useLanguage } from '../context/LanguageContext';
import { activityTypeLabel, formatDateTime, scheduleStatusBadge, scheduleStatusLabel } from '../utils/format';
import './Dashboard.css';

const MANAGER_ROLES = ['Root', 'SuperAdmin', 'DepartmentCoordinator'];

function activityDotClass(type) {
  const code = String(type || '').toLowerCase();
  if (code.endsWith('-create')) return 'dashboard-activity__dot--create';
  if (code.endsWith('-update')) return 'dashboard-activity__dot--update';
  if (code.endsWith('-delete') || code.includes('failed') || code.includes('blocked')) return 'dashboard-activity__dot--delete';
  return 'dashboard-activity__dot--schedule';
}

// Planlama akışının 4 adımı: her adımın "tamamlandı" durumu panel özetinden türetilir.
function buildWorkflowSteps(summary, examScenarioCount, t) {
  const latest = summary?.latestSchedule;
  const dataReady = ['courseCount', 'offeringCount', 'instructorCount', 'roomCount'].every((k) => (summary?.[k] ?? 0) > 0);
  const isPublished = String(latest?.status || '').toLowerCase() === 'published';

  return [
    {
      key: 'data',
      done: dataReady,
      title: t('pages.dashboard.step1Title'),
      desc: dataReady
        ? t('pages.dashboard.step1Done', {
            courses: summary.courseCount,
            offerings: summary.offeringCount,
            instructors: summary.instructorCount,
            rooms: summary.roomCount,
          })
        : t('pages.dashboard.step1Pending'),
      to: '/data/offerings',
      action: t('pages.dashboard.step1Action'),
    },
    {
      key: 'solve',
      done: Boolean(latest),
      title: t('pages.dashboard.step2Title'),
      desc: latest
        ? t('pages.dashboard.step2Done', { entries: latest.entryCount, hard: latest.hardViolations })
        : t('pages.dashboard.step2Pending'),
      to: '/schedule/solve',
      action: t('pages.dashboard.step2Action'),
    },
    {
      key: 'publish',
      done: isPublished,
      title: t('pages.dashboard.step3Title'),
      desc: isPublished
        ? t('pages.dashboard.step3Done', { date: formatDateTime(latest.publishedAt) })
        : t('pages.dashboard.step3Pending'),
      to: '/schedule/view',
      action: t('pages.dashboard.step3Action'),
    },
    {
      key: 'exam',
      done: examScenarioCount > 0,
      title: t('pages.dashboard.step4Title'),
      desc: examScenarioCount > 0
        ? t('pages.dashboard.step4Done', { count: examScenarioCount })
        : t('pages.dashboard.step4Pending'),
      to: '/exam-schedule',
      action: t('pages.dashboard.step4Action'),
    },
  ];
}

function WorkflowPanel({ steps, t }) {
  const doneCount = steps.filter((s) => s.done).length;
  const currentIndex = steps.findIndex((s) => !s.done);

  return (
    <section className="card workflow" aria-labelledby="workflow-title">
      <div className="workflow__header">
        <div>
          <h2 id="workflow-title" className="card-title">{t('pages.dashboard.workflowTitle')}</h2>
          <p className="page-subtitle">{t('pages.dashboard.workflowSubtitle')}</p>
        </div>
        <div className="workflow__progress-wrap">
          <span className="workflow__progress-text">
            {t('pages.dashboard.workflowProgress', { done: doneCount, total: steps.length })}
          </span>
          <div
            className="workflow__progress"
            role="progressbar"
            aria-valuemin={0}
            aria-valuemax={steps.length}
            aria-valuenow={doneCount}
          >
            <div className="workflow__progress-bar" style={{ width: `${(doneCount / steps.length) * 100}%` }} />
          </div>
        </div>
      </div>

      <ol className="workflow__steps">
        {steps.map((step, index) => {
          const state = step.done ? 'done' : index === currentIndex ? 'current' : 'pending';
          const statusLabel = {
            done: t('pages.dashboard.stepDone'),
            current: t('pages.dashboard.stepCurrent'),
            pending: t('pages.dashboard.stepPending'),
          }[state];

          return (
            <li key={step.key} className={`workflow-step workflow-step--${state}`}>
              <div className="workflow-step__top">
                <span className="workflow-step__num" aria-hidden="true">
                  {step.done ? <HiOutlineCheck /> : index + 1}
                </span>
                <span className="workflow-step__status">{statusLabel}</span>
              </div>
              <h3 className="workflow-step__title">{step.title}</h3>
              <p className="workflow-step__desc">{step.desc}</p>
              <Link
                to={step.to}
                className={`btn btn-sm ${state === 'current' ? 'btn-primary' : 'btn-secondary'} workflow-step__action`}
              >
                {step.action}
                <HiOutlineArrowRight aria-hidden="true" />
              </Link>
            </li>
          );
        })}
      </ol>
    </section>
  );
}

export default function Dashboard() {
  const toast = useToast();
  const { user } = useAuth();
  const { t, language } = useLanguage();
  const [summary, setSummary] = useState(null);
  const [examScenarioCount, setExamScenarioCount] = useState(0);
  const [loading, setLoading] = useState(true);
  const isManager = MANAGER_ROLES.includes(user?.role);

  const statCards = [
    { key: 'departmentCount', label: t('pages.dashboard.departments'), icon: HiOutlineAcademicCap, tone: 'primary' },
    { key: 'courseCount', label: t('pages.dashboard.courses'), icon: HiOutlineBookOpen, tone: 'success' },
    { key: 'instructorCount', label: t('pages.dashboard.instructors'), icon: HiOutlineUserGroup, tone: 'warning' },
    { key: 'roomCount', label: t('pages.dashboard.rooms'), icon: HiOutlineOfficeBuilding, tone: 'info' },
    { key: 'offeringCount', label: t('pages.dashboard.offerings'), icon: HiOutlineClipboardList, tone: 'navy' },
  ];

  useEffect(() => {
    const load = async () => {
      try {
        const res = await reportsApi.getDashboard();
        setSummary(res.data);
      } catch (error) {
        toast.error(error.friendlyMessage || t('common.loadError'));
      } finally {
        setLoading(false);
      }
    };

    load();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  useEffect(() => {
    if (!isManager) return;
    // Sınav adımı için yalnız kayıtlı sınav programı sayısı gerekir; hata panelin geri kalanını bozmasın.
    examsApi
      .listScenarios()
      .then((res) => setExamScenarioCount(Array.isArray(res.data) ? res.data.length : 0))
      .catch(() => setExamScenarioCount(0));
  }, [isManager]);

  const latest = summary?.latestSchedule;
  const activities = summary?.activities || [];

  return (
    <div className="page-container animate-fade-in">
      <div className="page-header">
        <div>
          <h1 className="page-title">{t('pages.dashboard.title')}</h1>
          <p className="page-subtitle">
            {summary?.activeSemesterName ? `${summary.activeSemesterName} · ` : ''}
            {t('pages.dashboard.subtitle')}
          </p>
        </div>
      </div>

      {isManager && !loading && summary && (
        <WorkflowPanel steps={buildWorkflowSteps(summary, examScenarioCount, t)} t={t} />
      )}

      <div className="dashboard-cards">
        {statCards.map((card) => {
          const Icon = card.icon;
          return (
            <div className="dashboard-card" key={card.key}>
              <div className={`dashboard-card__icon dashboard-card__icon--${card.tone}`}>
                <Icon aria-hidden="true" />
              </div>
              <div className="dashboard-card__info">
                <span className="dashboard-card__count">{loading ? '–' : summary?.[card.key] ?? 0}</span>
                <span className="dashboard-card__label">{card.label}</span>
              </div>
            </div>
          );
        })}
      </div>

      <div className="dashboard-grid">
        <section className="card">
          <div className="card-header">
            <div>
              <h2 className="card-title">{t('pages.dashboard.latestSchedule')}</h2>
              <p className="page-subtitle">
                {t('pages.dashboard.latestScheduleSubtitle', { semester: summary?.activeSemesterName || t('common.semester') })}
              </p>
            </div>
            {latest && (
              <span className={`badge ${scheduleStatusBadge(latest.status)}`}>
                {scheduleStatusLabel(latest.status, language)}
              </span>
            )}
          </div>

          {latest ? (
            <>
              {latest.name && (
                <p className="dashboard-schedule-name">
                  <span>{t('pages.dashboard.scheduleName')}:</span> {latest.name}
                </p>
              )}
              <div className="dashboard-schedule-info">
                <div className="dashboard-schedule-stat">
                  <span className="dashboard-schedule-stat__label">{t('pages.dashboard.entries')}</span>
                  <span className="dashboard-schedule-stat__value">{latest.entryCount}</span>
                </div>
                <div className="dashboard-schedule-stat">
                  <span className="dashboard-schedule-stat__label">{t('pages.dashboard.hardViolations')}</span>
                  <span className={`dashboard-schedule-stat__value ${latest.hardViolations > 0 ? 'is-bad' : 'is-good'}`}>
                    {latest.hardViolations}
                  </span>
                </div>
                <div className="dashboard-schedule-stat">
                  <span className="dashboard-schedule-stat__label">{t('pages.dashboard.softScore')}</span>
                  <span className="dashboard-schedule-stat__value">{latest.softScore}</span>
                </div>
                <div className="dashboard-schedule-stat">
                  <span className="dashboard-schedule-stat__label">{t('pages.dashboard.solveTime')}</span>
                  <span className="dashboard-schedule-stat__value">
                    {Number(latest.solveDuration ?? 0).toFixed(1)} sn
                  </span>
                </div>
              </div>
              <div className="stat-row">
                <strong>{t('pages.dashboard.published')}:</strong>{' '}
                {latest.publishedAt ? formatDateTime(latest.publishedAt) : t('pages.dashboard.draftOnly')}
              </div>
            </>
          ) : (
            <div className="datatable-empty">{t('pages.dashboard.noSchedule')}</div>
          )}
        </section>

        <section className="card">
          <div className="card-header">
            <div>
              <h2 className="card-title">{t('pages.dashboard.recentActivity')}</h2>
              <p className="page-subtitle">{t('pages.dashboard.auditTrail')}</p>
            </div>
          </div>
          {activities.length === 0 ? (
            <div className="datatable-empty">{t('pages.dashboard.noActivity')}</div>
          ) : (
            <ul className="dashboard-activities">
              {activities.map((activity) => (
                <li key={activity.id} className="dashboard-activity">
                  <span className={`dashboard-activity__dot ${activityDotClass(activity.type)}`} aria-hidden="true" />
                  <div className="dashboard-activity__content">
                    <span className="dashboard-activity__title">{activityTypeLabel(activity.type, language)}</span>
                    <span className="dashboard-activity__text">{activity.text}</span>
                    <span className="dashboard-activity__time">{formatDateTime(activity.createdAt)}</span>
                  </div>
                </li>
              ))}
            </ul>
          )}
        </section>
      </div>
    </div>
  );
}
