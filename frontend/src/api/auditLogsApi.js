import http from './http';
import ENDPOINTS from './endpoints';

const auditLogsApi = {
  getAll: (params) => http.get(ENDPOINTS.AUDIT_LOGS, { params }),
  getActivityTypes: () => http.get(ENDPOINTS.AUDIT_LOG_TYPES),
  // CSV indirme — blob response, browser save dialog'u tetiklenmeli
  exportCsv: (params) => http.get(ENDPOINTS.AUDIT_LOG_EXPORT, { params, responseType: 'blob' }),
};

export default auditLogsApi;
