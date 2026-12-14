import http from './http';
import ENDPOINTS from './endpoints';

const offeringsApi = {
  getAll: (params) => http.get(ENDPOINTS.OFFERINGS, { params }),
  getById: (id) => http.get(ENDPOINTS.OFFERING_BY_ID(id)),
  create: (data) => http.post(ENDPOINTS.OFFERINGS, data),
  update: (id, data) => http.put(ENDPOINTS.OFFERING_BY_ID(id), data),
  delete: (id) => http.delete(ENDPOINTS.OFFERING_BY_ID(id)),
  import: (formData) =>
    http.post(ENDPOINTS.IMPORT_CONFIRM('offerings'), formData, {
      headers: { 'Content-Type': 'multipart/form-data' },
    }),
};

export default offeringsApi;
