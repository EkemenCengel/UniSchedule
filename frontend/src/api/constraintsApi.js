import http from './http';
import ENDPOINTS from './endpoints';

const constraintsApi = {
  getAll: (params) => http.get(ENDPOINTS.CONSTRAINTS, { params }),
  getById: (id) => http.get(ENDPOINTS.CONSTRAINT_BY_ID(id)),
  create: (data) => http.post(ENDPOINTS.CONSTRAINTS, data),
  update: (id, data) => http.put(ENDPOINTS.CONSTRAINT_BY_ID(id), data),
  delete: (id) => http.delete(ENDPOINTS.CONSTRAINT_BY_ID(id)),
  getSettings: (params) => http.get(ENDPOINTS.CONSTRAINTS_SETTINGS, { params }),
  updateSettings: (data) => http.put(ENDPOINTS.CONSTRAINTS_SETTINGS, data),
};

export default constraintsApi;
