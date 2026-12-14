import http from './http';
import ENDPOINTS from './endpoints';

const programsApi = {
  getAll: (params) => http.get(ENDPOINTS.PROGRAMS, { params }),
  getById: (id) => http.get(ENDPOINTS.PROGRAM_BY_ID(id)),
  create: (data) => http.post(ENDPOINTS.PROGRAMS, data),
  update: (id, data) => http.put(ENDPOINTS.PROGRAM_BY_ID(id), data),
  delete: (id) => http.delete(ENDPOINTS.PROGRAM_BY_ID(id)),
};

export default programsApi;
