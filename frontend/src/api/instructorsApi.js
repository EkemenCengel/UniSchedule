import http from './http';
import ENDPOINTS from './endpoints';

const instructorsApi = {
  getAll: (params) => http.get(ENDPOINTS.INSTRUCTORS, { params }),
  getById: (id) => http.get(ENDPOINTS.INSTRUCTOR_BY_ID(id)),
  create: (data) => http.post(ENDPOINTS.INSTRUCTORS, data),
  update: (id, data) => http.put(ENDPOINTS.INSTRUCTOR_BY_ID(id), data),
  delete: (id) => http.delete(ENDPOINTS.INSTRUCTOR_BY_ID(id)),
  getAvailability: (id) => http.get(ENDPOINTS.INSTRUCTOR_AVAILABILITY(id)),
  updateAvailability: (id, data) => http.put(ENDPOINTS.INSTRUCTOR_AVAILABILITY(id), data),
  getMyAvailability: () => http.get(ENDPOINTS.INSTRUCTOR_ME_AVAILABILITY),
  updateMyAvailability: (data) => http.put(ENDPOINTS.INSTRUCTOR_ME_AVAILABILITY, data),
};

export default instructorsApi;
