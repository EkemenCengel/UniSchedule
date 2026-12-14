import http from './http';
import ENDPOINTS from './endpoints';

const violationsApi = {
  getAll: (params) => http.get(ENDPOINTS.VIOLATIONS, { params }),
  getSummary: (params) => http.get(ENDPOINTS.VIOLATIONS_SUMMARY, { params }),
  exportCsv: (params) => http.get(ENDPOINTS.VIOLATIONS_EXPORT, { params, responseType: 'blob' }),
};

export default violationsApi;
