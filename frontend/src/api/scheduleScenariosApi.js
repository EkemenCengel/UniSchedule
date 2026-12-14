import http from './http';
import ENDPOINTS from './endpoints';

const scheduleScenariosApi = {
  getAll: (params) => http.get(ENDPOINTS.SCHEDULE_SCENARIOS, { params }),
  getById: (id) => http.get(ENDPOINTS.SCHEDULE_SCENARIO_BY_ID(id)),
  create: (data) => http.post(ENDPOINTS.SCHEDULE_SCENARIOS, data),
  update: (id, data) => http.put(ENDPOINTS.SCHEDULE_SCENARIO_BY_ID(id), data),
  approve: (id) => http.post(ENDPOINTS.SCHEDULE_SCENARIO_APPROVE(id)),
  reject: (id) => http.post(ENDPOINTS.SCHEDULE_SCENARIO_REJECT(id)),
  delete: (id) => http.delete(ENDPOINTS.SCHEDULE_SCENARIO_BY_ID(id)),
};

export default scheduleScenariosApi;
