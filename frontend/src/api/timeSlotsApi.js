import http from './http';
import ENDPOINTS from './endpoints';

const timeSlotsApi = {
  getAll: (params) => http.get(ENDPOINTS.TIME_SLOTS, { params }),
  create: (data) => http.post(ENDPOINTS.TIME_SLOTS, data),
  update: (id, data) => http.put(ENDPOINTS.TIME_SLOT_BY_ID(id), data),
  delete: (id) => http.delete(ENDPOINTS.TIME_SLOT_BY_ID(id)),
  bulkCreate: (data) => http.post(ENDPOINTS.TIME_SLOTS_BULK, data),
};

export default timeSlotsApi;
