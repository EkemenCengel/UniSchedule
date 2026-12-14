import http from './http';
import ENDPOINTS from './endpoints';

const constraintInstancesApi = {
  getAll: (params) => http.get(ENDPOINTS.CONSTRAINT_INSTANCES, { params }),
  getById: (id) => http.get(ENDPOINTS.CONSTRAINT_INSTANCE_BY_ID(id)),
  create: (data) => http.post(ENDPOINTS.CONSTRAINT_INSTANCES, data),
  update: (id, data) => http.put(ENDPOINTS.CONSTRAINT_INSTANCE_BY_ID(id), data),
  toggle: (id) => http.post(ENDPOINTS.CONSTRAINT_INSTANCE_TOGGLE(id)),
  delete: (id) => http.delete(ENDPOINTS.CONSTRAINT_INSTANCE_BY_ID(id)),
};

export default constraintInstancesApi;
