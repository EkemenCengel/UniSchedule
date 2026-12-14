import http from './http';
import ENDPOINTS from './endpoints';

const constraintDefinitionsApi = {
  getAll: (params) => http.get(ENDPOINTS.CONSTRAINT_DEFINITIONS, { params }),
  getById: (id) => http.get(ENDPOINTS.CONSTRAINT_DEFINITION_BY_ID(id)),
  create: (data) => http.post(ENDPOINTS.CONSTRAINT_DEFINITIONS, data),
  update: (id, data) => http.put(ENDPOINTS.CONSTRAINT_DEFINITION_BY_ID(id), data),
  delete: (id) => http.delete(ENDPOINTS.CONSTRAINT_DEFINITION_BY_ID(id)),
};

export default constraintDefinitionsApi;
