import http from './http';
import ENDPOINTS from './endpoints';

const semestersApi = {
  getAll: () => http.get(ENDPOINTS.SEMESTERS),
  getActive: () => http.get(ENDPOINTS.SEMESTERS_ACTIVE),
};

export default semestersApi;
