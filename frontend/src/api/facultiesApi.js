import http from './http';
import ENDPOINTS from './endpoints';

const facultiesApi = {
  getAll: (params) => http.get(ENDPOINTS.FACULTIES, { params }),
  getById: (id) => http.get(ENDPOINTS.FACULTY_BY_ID(id)),
  create: (data) => http.post(ENDPOINTS.FACULTIES, data),
  update: (id, data) => http.put(ENDPOINTS.FACULTY_BY_ID(id), data),
  delete: (id) => http.delete(ENDPOINTS.FACULTY_BY_ID(id)),
};

export default facultiesApi;
