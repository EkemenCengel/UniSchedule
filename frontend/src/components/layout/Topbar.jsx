import { useEffect, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import {
  HiOutlineBell,
  HiOutlineMoon,
  HiOutlineSun,
  HiOutlineMenu,
  HiOutlineUser,
  HiOutlineLogout,
  HiOutlineLockClosed,
} from 'react-icons/hi';
import './Topbar.css';
import { useAuth } from '../../context/AuthContext';
import semestersApi from '../../api/semestersApi';
import notificationsApi from '../../api/notificationsApi';
import { useLanguage } from '../../context/LanguageContext';

export default function Topbar({ onMenuToggle, collapsed }) {
  const navigate = useNavigate();
  const [darkMode, setDarkMode] = useState(() => {
    try { return localStorage.getItem('theme') === 'dark'; } catch { return false; }
  });
  const [userMenuOpen, setUserMenuOpen] = useState(false);
  const [activeSemester, setActiveSemester] = useState(null);
  // Sweep #17 fix: önceden hardcoded `activeSemester ? 1 : 0` → gerçek unread sayısı.
  // 60 saniyede bir polling — yeni bildirimleri görmek için (server-sent events yok).
  const [unreadCount, setUnreadCount] = useState(0);
  const { user, logout } = useAuth();
  const { language, setLanguage, languages, t, translateRole } = useLanguage();

  useEffect(() => {
    semestersApi.getActive().then((res) => setActiveSemester(res.data)).catch(() => setActiveSemester(null));
  }, []);

  useEffect(() => {
    const refresh = () => {
      notificationsApi.getUnread()
        .then((res) => setUnreadCount(Array.isArray(res.data) ? res.data.length : 0))
        .catch(() => setUnreadCount(0));
    };
    refresh();
    const interval = setInterval(refresh, 60000);
    return () => clearInterval(interval);
  }, []);

  useEffect(() => {
    document.documentElement.setAttribute('data-theme', darkMode ? 'dark' : 'light');
    try { localStorage.setItem('theme', darkMode ? 'dark' : 'light'); } catch { /* localStorage devre dışı olabilir */ }
  }, [darkMode]);

  const toggleTheme = () => setDarkMode((prev) => !prev);

  return (
    <header className="topbar" style={{ '--sidebar-offset': collapsed ? 'var(--sidebar-collapsed)' : 'var(--sidebar-width)' }}>
      <div className="topbar__left">
        <button className="topbar__menu-btn" onClick={onMenuToggle}>
          <HiOutlineMenu />
        </button>

        <div className="topbar__semester">
          <div className="topbar__semester-select" style={{ display: 'flex', alignItems: 'center' }}>
            {activeSemester?.name || t('topbar.noActiveSemester')}
          </div>
        </div>
      </div>

      <div className="topbar__right">
        <div className="topbar__language">
          <select
            className="topbar__language-select"
            value={language}
            onChange={(event) => setLanguage(event.target.value)}
            aria-label={t('topbar.language')}
            title={t('topbar.language')}
          >
            {languages.map((item) => (
              <option key={item.code} value={item.code}>
                {item.label}
              </option>
            ))}
          </select>
        </div>

        <button className="topbar__icon-btn" onClick={toggleTheme} title={darkMode ? t('topbar.lightMode') : t('topbar.darkMode')}>
          {darkMode ? <HiOutlineSun /> : <HiOutlineMoon />}
        </button>

        <button
          className="topbar__icon-btn topbar__notification-btn"
          title={t('topbar.notifications')}
          onClick={() => navigate('/beu/notifications')}
        >
          <HiOutlineBell />
          {unreadCount > 0 && (
            <span className="topbar__notification-badge">{unreadCount > 99 ? '99+' : unreadCount}</span>
          )}
        </button>

        <div className="topbar__user-wrapper">
          <button className="topbar__user-btn" onClick={() => setUserMenuOpen(!userMenuOpen)}>
            <div className="topbar__user-avatar">
              <HiOutlineUser />
            </div>
            <span className="topbar__user-name">{user?.displayName || user?.username || t('common.user')}</span>
          </button>

          {userMenuOpen && (
            <div className="topbar__user-menu">
              <div className="topbar__user-menu-item">
                <HiOutlineUser />
                <span>{translateRole(user?.role)}</span>
              </div>
              <Link
                to="/change-password"
                className="topbar__user-menu-item"
                onClick={() => setUserMenuOpen(false)}
                style={{ textDecoration: 'none', color: 'inherit' }}
              >
                <HiOutlineLockClosed />
                <span>{t('topbar.changePassword') || 'Şifre Değiştir'}</span>
              </Link>
              <button className="topbar__user-menu-item" onClick={logout}>
                <HiOutlineLogout />
                <span>{t('topbar.logout')}</span>
              </button>
            </div>
          )}
        </div>
      </div>
    </header>
  );
}
