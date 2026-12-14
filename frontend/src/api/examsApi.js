import http from './http';
import ENDPOINTS from './endpoints';

const examsApi = {
  getAll: (params) => http.get(ENDPOINTS.EXAMS, { params }),
  getById: (id) => http.get(ENDPOINTS.EXAM_BY_ID(id)),
  create: (data) => http.post(ENDPOINTS.EXAMS, data),
  update: (id, data) => http.put(ENDPOINTS.EXAM_BY_ID(id), data),
  delete: (id) => http.delete(ENDPOINTS.EXAM_BY_ID(id)),

  // Sessions
  getSession: (sessionId) => http.get(ENDPOINTS.EXAM_SESSION_BY_ID(sessionId)),
  createSession: (data) => http.post(ENDPOINTS.EXAM_SESSIONS, data),
  updateSession: (sessionId, data) => http.put(ENDPOINTS.EXAM_SESSION_BY_ID(sessionId), data),
  deleteSession: (sessionId) => http.delete(ENDPOINTS.EXAM_SESSION_BY_ID(sessionId)),

  // Rooms
  addRoom: (data) => http.post(ENDPOINTS.EXAM_ROOMS, data),
  deleteRoom: (examRoomId) => http.delete(ENDPOINTS.EXAM_ROOM_BY_ID(examRoomId)),

  // Proctors
  assignProctor: (data) => http.post(ENDPOINTS.EXAM_PROCTORS, data),
  removeProctor: (proctorId) => http.delete(ENDPOINTS.EXAM_PROCTOR_BY_ID(proctorId)),
  getMyProctorDuties: () => http.get(ENDPOINTS.EXAM_PROCTORS_ME),

  // Exam Schedule Solver
  preflight: (params) => http.get(ENDPOINTS.EXAM_SCHEDULE_PREFLIGHT, { params }),
  // Sınav çözümü uzun sürebilir (solveTimeoutSeconds 120sn'ye kadar). Varsayılan 15sn'lik
  // HTTP timeout'u aşmasın diye uzun timeout — aksi halde "timeout" hatası alınır ama backend kaydeder.
  solve: (data) => http.post(ENDPOINTS.EXAM_SCHEDULE_SOLVE, data, { timeout: 200000 }),
  // Kayıtlı sınav senaryolarının listesi (isimden seçim için).
  listScenarios: (params) => http.get(ENDPOINTS.EXAM_SCHEDULE_SCENARIOS, { params }),
  // Kayıtlı sınav programını (senaryo) sil.
  deleteScenario: (id) => http.delete(ENDPOINTS.SCHEDULE_SCENARIO_BY_ID(id)),
  // Sınav oturumunu taşı (yeni tarih + zaman dilimi).
  moveSession: (data) => http.put(ENDPOINTS.EXAM_SCHEDULE_MOVE_SESSION, data),
  // Filtresiz genel görünüm: senaryonun tüm sınavları (grup/hoca/derslik seçmeden).
  getFull: (scenarioId) => http.get(ENDPOINTS.EXAM_SCHEDULE_FULL, { params: { scenarioId } }),
  getByGroup: (groupId, scenarioId) => http.get(ENDPOINTS.EXAM_SCHEDULE_BY_GROUP(groupId), { params: { scenarioId } }),
  // Bölüm bazlı görünüm: bir bölümün tüm sınavları.
  getByDepartment: (deptId, scenarioId) => http.get(ENDPOINTS.EXAM_SCHEDULE_BY_DEPARTMENT(deptId), { params: { scenarioId } }),
  getByInstructor: (instructorId, scenarioId) => http.get(ENDPOINTS.EXAM_SCHEDULE_BY_INSTRUCTOR(instructorId), { params: { scenarioId } }),
  getByRoom: (roomId, scenarioId) => http.get(ENDPOINTS.EXAM_SCHEDULE_BY_ROOM(roomId), { params: { scenarioId } }),
  autoAssignProctors: (scenarioId) => http.post(ENDPOINTS.EXAM_SCHEDULE_ASSIGN_PROCTORS(scenarioId)),
  exportPdf: (params) => http.get(ENDPOINTS.EXAM_SCHEDULE_EXPORT_PDF, { params, responseType: 'blob' }),
  exportExcel: (params) => http.get(ENDPOINTS.EXAM_SCHEDULE_EXPORT_EXCEL, { params, responseType: 'blob' }),
};

export default examsApi;
