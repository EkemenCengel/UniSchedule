import http from './http';
import ENDPOINTS from './endpoints';

const scheduleApi = {
  preflight: (params) => http.get(ENDPOINTS.SCHEDULE_PREFLIGHT, { params }),
  // Çözüm uzun sürebilir (backend solve timeout 30sn+). Varsayılan 15sn'lik HTTP timeout'u
  // aşmasın diye uzun timeout: aksi halde tarayıcı "timeout" der ama backend kaydı sürdürür.
  solve: (data) => http.post(ENDPOINTS.SCHEDULE_SOLVE, data, { timeout: 200000 }),
  getStatus: (params) => http.get(ENDPOINTS.SCHEDULE_STATUS, { params }),
  // Filtresiz genel görünüm: üretilen çizelgenin tamamını getirir (grup/hoca/derslik seçmeden).
  getFull: (params) => http.get(ENDPOINTS.SCHEDULE_FULL, { params }),
  // Kayıtlı çizelgelerin listesi (isimden seçim için).
  list: (params) => http.get(ENDPOINTS.SCHEDULE_LIST, { params }),
  // Kayıtlı bir çizelgeyi sil.
  removeSchedule: (id) => http.delete(ENDPOINTS.SCHEDULE_DELETE(id)),
  saveDraft: (params) => http.post(ENDPOINTS.SCHEDULE_SAVE_DRAFT, null, { params }),
  publish: (params) => http.post(ENDPOINTS.SCHEDULE_PUBLISH, null, { params }),
  getByGroup: (groupId, params) => http.get(ENDPOINTS.SCHEDULE_BY_GROUP(groupId), { params }),
  // Bölüm bazlı görünüm: bir bölümün tüm çizelgesi.
  getByDepartment: (deptId, params) => http.get(ENDPOINTS.SCHEDULE_BY_DEPARTMENT(deptId), { params }),
  // Sweep #12 — öğrenci kendi grup schedule'ını çeker (token'dan student_group_id alınır)
  getMine: (params) => http.get(ENDPOINTS.SCHEDULE_ME, { params }),
  getByInstructor: (instructorId, params) => http.get(ENDPOINTS.SCHEDULE_BY_INSTRUCTOR(instructorId), { params }),
  getByRoom: (roomId, params) => http.get(ENDPOINTS.SCHEDULE_BY_ROOM(roomId), { params }),
  move: (data) => http.put(ENDPOINTS.SCHEDULE_MOVE, data),
  validateMove: (data) => http.post(ENDPOINTS.SCHEDULE_VALIDATE_MOVE, data),
  exportPdf: (params) => http.get(ENDPOINTS.SCHEDULE_EXPORT_PDF, { params, responseType: 'blob' }),
  exportExcel: (params) => http.get(ENDPOINTS.SCHEDULE_EXPORT_EXCEL, { params, responseType: 'blob' }),
};

export default scheduleApi;
