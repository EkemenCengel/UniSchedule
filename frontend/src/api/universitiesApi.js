import http from './http';
import ENDPOINTS from './endpoints';

const universitiesApi = {
  getAll: (params) => http.get(ENDPOINTS.UNIVERSITIES, { params }),
  getById: (id) => http.get(ENDPOINTS.UNIVERSITY_BY_ID(id)),
  create: (data) => http.post(ENDPOINTS.UNIVERSITIES, data),
  update: (id, data) => http.put(ENDPOINTS.UNIVERSITY_BY_ID(id), data),
  delete: (id) => http.delete(ENDPOINTS.UNIVERSITY_BY_ID(id)),
};

export default universitiesApi;
