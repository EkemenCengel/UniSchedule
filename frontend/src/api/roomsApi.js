import http from './http';
import ENDPOINTS from './endpoints';

const roomsApi = {
  getAll: (params) => http.get(ENDPOINTS.ROOMS, { params }),
  getById: (id) => http.get(ENDPOINTS.ROOM_BY_ID(id)),
  create: (data) => http.post(ENDPOINTS.ROOMS, data),
  update: (id, data) => http.put(ENDPOINTS.ROOM_BY_ID(id), data),
  delete: (id) => http.delete(ENDPOINTS.ROOM_BY_ID(id)),
};

export default roomsApi;
