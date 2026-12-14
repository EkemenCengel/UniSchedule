import http from './http';
import ENDPOINTS from './endpoints';

const academicTermsApi = {
  getAll: (params) => http.get(ENDPOINTS.ACADEMIC_TERMS, { params }),
  getActive: () => http.get(ENDPOINTS.ACADEMIC_TERM_ACTIVE),
  getById: (id) => http.get(ENDPOINTS.ACADEMIC_TERM_BY_ID(id)),
  create: (data) => http.post(ENDPOINTS.ACADEMIC_TERMS, data),
  update: (id, data) => http.put(ENDPOINTS.ACADEMIC_TERM_BY_ID(id), data),
  clone: (id, data) => http.post(ENDPOINTS.ACADEMIC_TERM_CLONE(id), data),
  delete: (id) => http.delete(ENDPOINTS.ACADEMIC_TERM_BY_ID(id)),
};

export default academicTermsApi;
