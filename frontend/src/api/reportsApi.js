import http from './http';
import ENDPOINTS from './endpoints';

const reportsApi = {
  getDashboard: (params) => http.get(ENDPOINTS.REPORTS_DASHBOARD, { params }),
  getRoomUsage: (params) => http.get(ENDPOINTS.REPORTS_ROOM_USAGE, { params }),
  getWorkload: (params) => http.get(ENDPOINTS.REPORTS_WORKLOAD, { params }),
  getDensity: (params) => http.get(ENDPOINTS.REPORTS_DENSITY, { params }),
};

export default reportsApi;
