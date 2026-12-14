import http from './http';
import ENDPOINTS from './endpoints';

const groupsApi = {
  getAll: (params) => http.get(ENDPOINTS.STUDENT_GROUPS, { params }),
  getById: (id) => http.get(ENDPOINTS.STUDENT_GROUP_BY_ID(id)),
  create: (data) => http.post(ENDPOINTS.STUDENT_GROUPS, data),
  update: (id, data) => http.put(ENDPOINTS.STUDENT_GROUP_BY_ID(id), data),
  delete: (id) => http.delete(ENDPOINTS.STUDENT_GROUP_BY_ID(id)),
};

export default groupsApi;
