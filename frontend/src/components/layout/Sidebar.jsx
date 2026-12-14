import { useEffect, useMemo, useState } from 'react';
import { NavLink, useLocation } from 'react-router-dom';
import {
  HiOutlineHome,
  HiOutlineAcademicCap,
  HiOutlineBookOpen,
  HiOutlineUserGroup,
  HiOutlineOfficeBuilding,
  HiOutlineUsers,
  HiOutlineClock,
  HiOutlineClipboardList,
  HiOutlineAdjustments,
  HiOutlineLightningBolt,
  HiOutlineCalendar,
  HiOutlineUpload,
  HiOutlineExclamationCircle,
  HiOutlineChartBar,
  HiOutlineLink,
  HiOutlineBell,
  HiOutlineChevronDown,
  HiOutlineChevronLeft,
  HiOutlineX,
  HiOutlineShieldCheck,
  HiOutlineDatabase,
  HiOutlineCollection,
  HiOutlineDocumentText,
  HiOutlineCog,
  HiOutlineUserCircle,
  HiOutlineViewGrid,
  HiOutlineLibrary,
} from 'react-icons/hi';
import './Sidebar.css';
import { useAuth } from '../../context/AuthContext';
import { useLanguage } from '../../context/LanguageContext';

const ADMINS = ['Root', 'SuperAdmin'];
const MANAGERS = ['Root', 'SuperAdmin', 'DepartmentCoordinator'];

// Menü iş akışı sırasıyla gruplanır: önce günlük kullanılan planlama ekranları
// (Ders Programı → Sınav Programı), ardından bunları besleyen veriler ve kurallar,
// en sonda nadiren değişen akademik yapı ve sistem ekranları.
// Her öğenin `roles` listesi AppRoutes'taki ProtectedRoute kısıtlarıyla aynıdır.
const menuItems = [
  { labelKey: 'sidebar.dashboard', icon: HiOutlineHome, path: '/', roles: ['Root', 'SuperAdmin', 'DepartmentCoordinator', 'Instructor', 'Assistant'] },
  {
    labelKey: 'sidebar.myProfile',
    icon: HiOutlineUserCircle,
    isGroup: true,
    defaultOpen: true,
    roles: ['Instructor'],
    children: [
      { labelKey: 'sidebar.myAvailability', icon: HiOutlineCalendar, path: '/instructor/portal', roles: ['Instructor'] },
      { labelKey: 'sidebar.mySchedule', icon: HiOutlineClock, path: '/schedule/view', roles: ['Instructor'] },
      { labelKey: 'sidebar.notifications', icon: HiOutlineBell, path: '/beu/notifications', roles: ['Instructor'] },
    ],
  },
  {
    labelKey: 'sidebar.assistantHub',
    icon: HiOutlineShieldCheck,
    isGroup: true,
    defaultOpen: true,
    roles: ['Assistant'],
    children: [
      { labelKey: 'sidebar.assistantPortal', icon: HiOutlineShieldCheck, path: '/assistant/portal', roles: ['Assistant'] },
      { labelKey: 'sidebar.myProctoring', icon: HiOutlineClipboardList, path: '/assistant/proctoring', roles: ['Assistant'] },
      { labelKey: 'sidebar.mySchedule', icon: HiOutlineClock, path: '/schedule/view', roles: ['Assistant'] },
      // Model B: Asistanın sınav programı oluşturma ve gözetmen atama yetkisi
      { labelKey: 'sidebar.exams', icon: HiOutlineDocumentText, path: '/beu/exams', roles: ['Assistant'] },
      { labelKey: 'sidebar.examSchedule', icon: HiOutlineLightningBolt, path: '/exam-schedule', roles: ['Assistant'] },
      { labelKey: 'sidebar.notifications', icon: HiOutlineBell, path: '/beu/notifications', roles: ['Assistant'] },
    ],
  },
  {
    labelKey: 'sidebar.groupCourseSchedule',
    icon: HiOutlineViewGrid,
    isGroup: true,
    defaultOpen: true,
    roles: MANAGERS,
    children: [
      { labelKey: 'sidebar.solveSchedule', icon: HiOutlineLightningBolt, path: '/schedule/solve', roles: MANAGERS },
      { labelKey: 'sidebar.viewSchedule', icon: HiOutlineCalendar, path: '/schedule/view', roles: MANAGERS },
      { labelKey: 'sidebar.scheduleScenarios', icon: HiOutlineCollection, path: '/beu/schedule-scenarios', roles: MANAGERS },
      { labelKey: 'sidebar.violations', icon: HiOutlineExclamationCircle, path: '/violations', roles: MANAGERS },
    ],
  },
  {
    labelKey: 'sidebar.groupExamSchedule',
    icon: HiOutlineDocumentText,
    isGroup: true,
    roles: MANAGERS,
    children: [
      { labelKey: 'sidebar.exams', icon: HiOutlineDocumentText, path: '/beu/exams', roles: MANAGERS },
      { labelKey: 'sidebar.examSchedule', icon: HiOutlineLightningBolt, path: '/exam-schedule', roles: MANAGERS },
    ],
  },
  {
    labelKey: 'sidebar.groupData',
    icon: HiOutlineDatabase,
    isGroup: true,
    roles: MANAGERS,
    children: [
      { labelKey: 'sidebar.departments',   icon: HiOutlineOfficeBuilding, path: '/data/departments',    roles: ADMINS },
      { labelKey: 'sidebar.courses',       icon: HiOutlineBookOpen,       path: '/data/courses',        roles: MANAGERS },
      { labelKey: 'sidebar.offerings',     icon: HiOutlineClipboardList,  path: '/data/offerings',      roles: MANAGERS },
      { labelKey: 'sidebar.instructors',   icon: HiOutlineUserGroup,      path: '/data/instructors',    roles: MANAGERS },
      { labelKey: 'sidebar.rooms',         icon: HiOutlineLibrary,        path: '/data/rooms',          roles: ADMINS },
      { labelKey: 'sidebar.studentGroups', icon: HiOutlineUsers,          path: '/data/student-groups', roles: MANAGERS },
      { labelKey: 'sidebar.timeSlots',     icon: HiOutlineClock,          path: '/data/time-slots',     roles: ADMINS },
      { labelKey: 'sidebar.importExport',  icon: HiOutlineUpload,         path: '/import-export',       roles: ADMINS },
    ],
  },
  {
    labelKey: 'sidebar.groupRules',
    icon: HiOutlineAdjustments,
    isGroup: true,
    roles: MANAGERS,
    children: [
      { labelKey: 'sidebar.constraintPolicy', icon: HiOutlineAdjustments, path: '/constraints', roles: MANAGERS },
      { labelKey: 'sidebar.constraintDefinitions', icon: HiOutlineCog, path: '/beu/constraint-definitions', roles: ADMINS },
      { labelKey: 'sidebar.constraintInstances', icon: HiOutlineCollection, path: '/beu/constraint-instances', roles: MANAGERS },
      { labelKey: 'sidebar.courseRelationships', icon: HiOutlineLink, path: '/beu/course-relationships', roles: MANAGERS },
    ],
  },
  {
    labelKey: 'sidebar.groupAcademic',
    icon: HiOutlineAcademicCap,
    isGroup: true,
    roles: ADMINS,
    children: [
      { labelKey: 'sidebar.academicTerms', icon: HiOutlineCalendar, path: '/beu/academic-terms', roles: ADMINS },
      { labelKey: 'sidebar.universities', icon: HiOutlineAcademicCap, path: '/beu/universities', roles: ADMINS },
      { labelKey: 'sidebar.faculties', icon: HiOutlineOfficeBuilding, path: '/beu/faculties', roles: ADMINS },
      { labelKey: 'sidebar.programs', icon: HiOutlineBookOpen, path: '/beu/programs', roles: ADMINS },
      { labelKey: 'sidebar.curricula', icon: HiOutlineClipboardList, path: '/beu/curricula', roles: ADMINS },
    ],
  },
  {
    labelKey: 'sidebar.groupSystem',
    icon: HiOutlineChartBar,
    isGroup: true,
    roles: MANAGERS,
    children: [
      { labelKey: 'sidebar.reports', icon: HiOutlineChartBar, path: '/reports', roles: MANAGERS },
      { labelKey: 'sidebar.notifications', icon: HiOutlineBell, path: '/beu/notifications', roles: MANAGERS },
      { labelKey: 'sidebar.auditLogs', icon: HiOutlineShieldCheck, path: '/audit-logs', roles: ADMINS },
    ],
  },
];

// Grup açık/kapalı tercihi tarayıcıda saklanır (sayfa yenilense de korunur).
const OPEN_GROUPS_KEY = 'unischedule.sidebar.openGroups';

function readOpenGroups() {
  try {
    const raw = localStorage.getItem(OPEN_GROUPS_KEY);
    const parsed = raw ? JSON.parse(raw) : {};
    return parsed && typeof parsed === 'object' ? parsed : {};
  } catch {
    return {};
  }
}

export default function Sidebar({ collapsed, mobileOpen, onToggle, onMobileClose }) {
  const location = useLocation();
  const { user } = useAuth();
  const { t } = useLanguage();
  const [openGroups, setOpenGroups] = useState(readOpenGroups);

  const visibleItems = useMemo(() => {
    return menuItems
      .map((item) => {
        if (item.isGroup) {
          const children = item.children.filter((child) => !child.roles || child.roles.includes(user?.role));
          return { ...item, children };
        }
        return item;
      })
      .filter((item) => (!item.roles || item.roles.includes(user?.role)) && (!item.isGroup || item.children.length > 0));
  }, [user]);

  const isChildActive = (children) => children?.some((child) => location.pathname === child.path);

  // Kullanıcının açıkça seçtiği durum öncelikli; yoksa aktif sayfanın grubu ya da defaultOpen.
  const isGroupOpen = (group) => openGroups[group.labelKey] ?? (Boolean(group.defaultOpen) || isChildActive(group.children));

  const toggleGroup = (group) => {
    setOpenGroups((prev) => ({ ...prev, [group.labelKey]: !isGroupOpen(group) }));
  };

  // Kapalı bir gruptaki sayfaya (ör. panel kısayolu ile) gidilirse o grubu aç.
  useEffect(() => {
    const activeGroup = visibleItems.find((item) => item.isGroup && isChildActive(item.children));
    if (activeGroup && openGroups[activeGroup.labelKey] === false) {
      setOpenGroups((prev) => ({ ...prev, [activeGroup.labelKey]: true }));
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [location.pathname, visibleItems]);

  useEffect(() => {
    try {
      localStorage.setItem(OPEN_GROUPS_KEY, JSON.stringify(openGroups));
    } catch {
      /* depolama kapalıysa tercih yalnız oturum boyunca geçerli */
    }
  }, [openGroups]);

  return (
    <aside className={`sidebar ${collapsed ? 'sidebar--collapsed' : ''} ${mobileOpen ? 'sidebar--mobile-open' : ''}`}>
      <div className="sidebar__logo">
        <div className="sidebar__logo-icon">
          <HiOutlineCalendar />
        </div>
        {!collapsed && (
          <div className="sidebar__logo-text">
            <span className="sidebar__logo-title">UniSchedule</span>
            <span className="sidebar__logo-subtitle">{t('sidebar.tagline')}</span>
          </div>
        )}
        {mobileOpen && (
          <button className="sidebar__mobile-close" onClick={onMobileClose} aria-label={t('sidebar.close')}>
            <HiOutlineX />
          </button>
        )}
      </div>

      <nav className="sidebar__nav">
        {visibleItems.map((item) => {
          if (item.isGroup) {
            const isOpen = isGroupOpen(item);
            const isActive = isChildActive(item.children);
            const GroupIcon = item.icon;
            const itemsId = `sidebar-group-${item.labelKey.replace(/\W/g, '-')}`;

            return (
              <div key={item.labelKey} className="sidebar__group">
                {!collapsed && (
                  <button
                    type="button"
                    className={`sidebar__group-toggle ${isActive ? 'active' : ''}`}
                    onClick={() => toggleGroup(item)}
                    aria-expanded={isOpen}
                    aria-controls={itemsId}
                  >
                    {GroupIcon && <GroupIcon className="sidebar__group-icon" aria-hidden="true" />}
                    <span className="sidebar__group-label">{t(item.labelKey)}</span>
                    {!isOpen && <span className="sidebar__group-count">{item.children.length}</span>}
                    <HiOutlineChevronDown className={`sidebar__group-arrow ${isOpen ? 'open' : ''}`} aria-hidden="true" />
                  </button>
                )}
                <div id={itemsId} className={`sidebar__group-items ${isOpen || collapsed ? 'open' : ''}`}>
                  <div className="sidebar__group-inner">
                  {item.children.map((child) => (
                    <NavLink
                      // Sweep #15 fix: Asistan grubunda 3 child aynı path'i (`/assistant/portal`)
                      // paylaşıyor. `key={child.path}` React duplicate key warning üretiyor;
                      // labelKey her child için unique olduğundan onu key olarak kullan.
                      key={child.labelKey}
                      to={child.path}
                      className={({ isActive: active }) =>
                        `sidebar__link ${active ? 'sidebar__link--active' : ''} ${collapsed ? 'sidebar__link--collapsed' : ''}`
                      }
                      title={collapsed ? t(child.labelKey) : undefined}
                    >
                      <child.icon className="sidebar__link-icon" />
                      {!collapsed && <span>{t(child.labelKey)}</span>}
                    </NavLink>
                  ))}
                  </div>
                </div>
              </div>
            );
          }

          return (
            <NavLink
              key={item.path}
              to={item.path}
              className={({ isActive: active }) =>
                `sidebar__link ${active ? 'sidebar__link--active' : ''} ${collapsed ? 'sidebar__link--collapsed' : ''}`
              }
              title={collapsed ? t(item.labelKey) : undefined}
              end={item.path === '/'}
            >
              <item.icon className="sidebar__link-icon" />
              {!collapsed && <span>{t(item.labelKey)}</span>}
            </NavLink>
          );
        })}
      </nav>

      <button className="sidebar__collapse-btn" onClick={onToggle}>
        <HiOutlineChevronLeft className={`sidebar__collapse-icon ${collapsed ? 'rotated' : ''}`} />
        {!collapsed && <span>{t('sidebar.collapse')}</span>}
      </button>
    </aside>
  );
}
