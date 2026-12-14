import http from './http';
import ENDPOINTS from './endpoints';

const courseRelationshipsApi = {
  // CourseDepartment
  getDepartments: (params) => http.get(ENDPOINTS.COURSE_DEPARTMENTS, { params }),
  addDepartment: (data) => http.post(ENDPOINTS.COURSE_DEPARTMENTS, data),
  removeDepartment: (id) => http.delete(ENDPOINTS.COURSE_DEPARTMENT_BY_ID(id)),

  // CourseEquivalence
  getEquivalences: (params) => http.get(ENDPOINTS.COURSE_EQUIVALENCES, { params }),
  addEquivalence: (data) => http.post(ENDPOINTS.COURSE_EQUIVALENCES, data),
  removeEquivalence: (id) => http.delete(ENDPOINTS.COURSE_EQUIVALENCE_BY_ID(id)),
};

export default courseRelationshipsApi;
