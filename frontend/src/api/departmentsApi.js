import http from './http';
import ENDPOINTS from './endpoints';

const departmentsApi = {
  getAll: (params) => http.get(ENDPOINTS.DEPARTMENTS, { params }),
  getById: (id) => http.get(ENDPOINTS.DEPARTMENT_BY_ID(id)),
  create: (data) => http.post(ENDPOINTS.DEPARTMENTS, data),
  update: (id, data) => http.put(ENDPOINTS.DEPARTMENT_BY_ID(id), data),
  delete: (id) => http.delete(ENDPOINTS.DEPARTMENT_BY_ID(id)),
  import: (formData) =>
    http.post(ENDPOINTS.IMPORT_CONFIRM('departments'), formData, {
      headers: { 'Content-Type': 'multipart/form-data' },
    }),
};

export default departmentsApi;
