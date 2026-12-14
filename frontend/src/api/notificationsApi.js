import http from './http';
import ENDPOINTS from './endpoints';

const notificationsApi = {
  getMine: () => http.get(ENDPOINTS.NOTIFICATIONS),
  getUnread: () => http.get(ENDPOINTS.NOTIFICATIONS_UNREAD),
  markRead: (id) => http.post(ENDPOINTS.NOTIFICATION_READ(id)),
  markAllRead: () => http.post(ENDPOINTS.NOTIFICATIONS_READ_ALL),
  delete: (id) => http.delete(ENDPOINTS.NOTIFICATION_BY_ID(id)),
};

export default notificationsApi;
