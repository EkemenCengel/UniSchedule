import http from './http';
import ENDPOINTS from './endpoints';

const curriculaApi = {
  getAll: (params) => http.get(ENDPOINTS.CURRICULA, { params }),
  getById: (id) => http.get(ENDPOINTS.CURRICULUM_BY_ID(id)),
  create: (data) => http.post(ENDPOINTS.CURRICULA, data),
  update: (id, data) => http.put(ENDPOINTS.CURRICULUM_BY_ID(id), data),
  delete: (id) => http.delete(ENDPOINTS.CURRICULUM_BY_ID(id)),
};

export default curriculaApi;
