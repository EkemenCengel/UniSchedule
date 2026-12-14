import http from './http';
import ENDPOINTS from './endpoints';

const coursesApi = {
  getAll: (params) => http.get(ENDPOINTS.COURSES, { params }),
  getById: (id) => http.get(ENDPOINTS.COURSE_BY_ID(id)),
  create: (data) => http.post(ENDPOINTS.COURSES, data),
  update: (id, data) => http.put(ENDPOINTS.COURSE_BY_ID(id), data),
  delete: (id) => http.delete(ENDPOINTS.COURSE_BY_ID(id)),
};

export default coursesApi;
