import { useState, useEffect } from 'react';
import notificationsApi from '../../api/notificationsApi';
import { useToast } from '../../components/common/Toast';
import { useLanguage } from '../../context/LanguageContext';

export default function NotificationsPage() {
  const { t } = useLanguage();
  const toast = useToast();
  const [notifications, setNotifications] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(null);

  const load = async () => {
    setLoading(true);
    try {
      const res = await notificationsApi.getMine();
      setNotifications(res.data || []);
    } catch {
      setError(t('pages.beu.notifications.loadError'));
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => { load(); }, []);

  const handleMarkRead = async (id) => {
    try {
      await notificationsApi.markRead(id);
      await load();
    } catch (e) {
      toast.error(e.friendlyMessage || t('pages.beu.notifications.loadError') || 'Bildirim güncellenemedi.');
    }
  };

  const handleMarkAllRead = async () => {
    try {
      await notificationsApi.markAllRead();
      await load();
    } catch (e) {
      toast.error(e.friendlyMessage || t('pages.beu.notifications.loadError') || 'Bildirimler güncellenemedi.');
    }
  };

  const handleDelete = async (id) => {
    try {
      await notificationsApi.delete(id);
      await load();
    } catch (e) {
      toast.error(e.friendlyMessage || t('common.deleteError') || 'Kayıt silinemedi.');
    }
  };

  const unreadCount = notifications.filter((n) => !n.isRead).length;

  return (
    <div className="page-container animate-fade-in">
      <div className="card" style={{ marginBottom: 'var(--space-6)' }}>
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 'var(--space-3)' }}>
          <div>
            <h1 className="page-title" style={{ margin: 0 }}>{t('pages.beu.notifications.title')}</h1>
            <p className="page-subtitle" style={{ margin: 0 }}>
              {t('pages.beu.notifications.subtitle')}
            </p>
          </div>
          {unreadCount > 0 && (
            <button className="btn btn-secondary" onClick={handleMarkAllRead}>
              {t('pages.beu.notifications.markAllRead')} ({unreadCount})
            </button>
          )}
        </div>
      </div>

      {loading && <div className="card"><p>{t('common.loading')}</p></div>}
      {error && <div className="card" style={{ color: 'var(--color-danger)' }}><p>{error}</p></div>}

      {!loading && !error && notifications.length === 0 && (
        <div className="card"><p style={{ color: 'var(--text-secondary)' }}>{t('pages.beu.notifications.noNotifications')}</p></div>
      )}

      {!loading && notifications.map((n) => (
        <div
          key={n.id}
          className="card"
          style={{
            marginBottom: 'var(--space-3)',
            borderLeft: n.isRead ? '4px solid var(--border-color)' : '4px solid var(--color-primary)',
            opacity: n.isRead ? 0.75 : 1,
          }}
        >
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: 'var(--space-3)' }}>
            <div style={{ flex: 1 }}>
              <div style={{ display: 'flex', alignItems: 'center', gap: 'var(--space-2)', marginBottom: 'var(--space-1)' }}>
                <span
                  style={{
                    fontSize: 11,
                    textTransform: 'uppercase',
                    letterSpacing: '0.06em',
                    padding: '2px 8px',
                    borderRadius: 999,
                    background: 'var(--surface-2)',
                    color: 'var(--text-secondary)',
                  }}
                >
                  {n.type}
                </span>
                {!n.isRead && (
                  <span
                    style={{
                      width: 8,
                      height: 8,
                      borderRadius: '50%',
                      background: 'var(--color-primary)',
                      display: 'inline-block',
                    }}
                  />
                )}
              </div>
              <strong style={{ fontSize: 15 }}>{n.title}</strong>
              <p style={{ margin: '4px 0 0', color: 'var(--text-secondary)', lineHeight: 1.6 }}>{n.message}</p>
              <span style={{ fontSize: 12, color: 'var(--text-muted)', marginTop: 4, display: 'block' }}>
                {new Date(n.createdAt).toLocaleString()}
              </span>
            </div>
            <div style={{ display: 'flex', gap: 'var(--space-2)', flexShrink: 0 }}>
              {!n.isRead && (
                <button className="btn btn-secondary btn-sm" onClick={() => handleMarkRead(n.id)}>
                  {t('pages.beu.notifications.markRead')}
                </button>
              )}
              <button className="btn btn-danger btn-sm" onClick={() => handleDelete(n.id)}>
                {t('common.delete')}
              </button>
            </div>
          </div>
        </div>
      ))}
    </div>
  );
}
