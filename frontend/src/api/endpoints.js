const ENDPOINTS = {
  AUDIT_LOGS: '/audit-logs',
  AUDIT_LOG_TYPES: '/audit-logs/activity-types',
  AUDIT_LOG_EXPORT: '/audit-logs/export',

  AUTH_LOGIN: '/auth/login',
  AUTH_STUDENT_LOGIN: '/auth/student-login',
  AUTH_STUDENT_LOGIN_OPTIONS: '/auth/student-login/options',
  AUTH_ME: '/auth/me',
  AUTH_CHANGE_PASSWORD: '/auth/change-password',
  AUTH_FORGOT_PASSWORD: '/auth/forgot-password',
  AUTH_RESET_PASSWORD: '/auth/reset-password',
  USERS: '/users',
  USER_BY_ID: (id) => `/users/${id}`,
  ROLES: '/roles',

  DEPARTMENTS: '/departments',
  DEPARTMENT_BY_ID: (id) => `/departments/${id}`,

  COURSES: '/courses',
  COURSE_BY_ID: (id) => `/courses/${id}`,

  INSTRUCTORS: '/instructors',
  INSTRUCTOR_BY_ID: (id) => `/instructors/${id}`,
  INSTRUCTOR_AVAILABILITY: (id) => `/instructors/${id}/availability`,
  INSTRUCTOR_ME_AVAILABILITY: '/instructors/me/availability',

  ROOMS: '/rooms',
  ROOM_BY_ID: (id) => `/rooms/${id}`,

  STUDENT_GROUPS: '/student-groups',
  STUDENT_GROUP_BY_ID: (id) => `/student-groups/${id}`,

  TIME_SLOTS: '/time-slots',
  TIME_SLOT_BY_ID: (id) => `/time-slots/${id}`,
  TIME_SLOTS_BULK: '/time-slots/bulk-create',

  OFFERINGS: '/offerings',
  OFFERING_BY_ID: (id) => `/offerings/${id}`,

  CONSTRAINTS: '/constraints',
  CONSTRAINT_BY_ID: (id) => `/constraints/${id}`,
  CONSTRAINTS_SETTINGS: '/constraints/settings',

  SEMESTERS: '/semesters',
  SEMESTER_BY_ID: (id) => `/semesters/${id}`,
  SEMESTERS_ACTIVE: '/semesters/active',

  SCHEDULE_PREFLIGHT: '/schedule/preflight',
  SCHEDULE_SOLVE: '/schedule/solve',
  SCHEDULE_STATUS: '/schedule/status',
  SCHEDULE_FULL: '/schedule/full',
  SCHEDULE_LIST: '/schedule/list',
  SCHEDULE_SAVE_DRAFT: '/schedule/save-draft',
  SCHEDULE_PUBLISH: '/schedule/publish',
  SCHEDULE_BY_GROUP: (groupId) => `/schedule/by-group/${groupId}`,
  SCHEDULE_BY_DEPARTMENT: (deptId) => `/schedule/by-department/${deptId}`,
  SCHEDULE_DELETE: (id) => `/schedule/${id}`,
  SCHEDULE_ME: '/schedule/me',
  SCHEDULE_BY_INSTRUCTOR: (instructorId) => `/schedule/by-instructor/${instructorId}`,
  SCHEDULE_BY_ROOM: (roomId) => `/schedule/by-room/${roomId}`,
  SCHEDULE_MOVE: '/schedule/move',
  SCHEDULE_VALIDATE_MOVE: '/schedule/validate-move',
  SCHEDULE_EXPORT_PDF: '/schedule/export/pdf',
  SCHEDULE_EXPORT_EXCEL: '/schedule/export/excel',

  VIOLATIONS: '/violations',
  VIOLATIONS_SUMMARY: '/violations/summary',
  VIOLATIONS_EXPORT: '/violations/export',

  IMPORT_TEMPLATE: (entity) => `/import/template/${entity}`,
  IMPORT_VALIDATE: (entity) => `/import/validate/${entity}`,
  IMPORT_CONFIRM: (entity) => `/import/confirm/${entity}`,
  EXPORT: (entity) => `/export/${entity}`,

  REPORTS_DASHBOARD: '/reports/dashboard',
  REPORTS_ROOM_USAGE: '/reports/room-usage',
  REPORTS_WORKLOAD: '/reports/workload',
  REPORTS_DENSITY: '/reports/density',

  // BEU Schema v4 endpoints
  UNIVERSITIES: '/universities',
  UNIVERSITY_BY_ID: (id) => `/universities/${id}`,

  COURSE_DEPARTMENTS: '/course-departments',
  COURSE_DEPARTMENT_BY_ID: (id) => `/course-departments/${id}`,

  COURSE_EQUIVALENCES: '/course-equivalences',
  COURSE_EQUIVALENCE_BY_ID: (id) => `/course-equivalences/${id}`,

  FACULTIES: '/faculties',
  FACULTY_BY_ID: (id) => `/faculties/${id}`,

  PROGRAMS: '/programs',
  PROGRAM_BY_ID: (id) => `/programs/${id}`,

  CURRICULA: '/curricula',
  CURRICULUM_BY_ID: (id) => `/curricula/${id}`,

  ACADEMIC_TERMS: '/academic-terms',
  ACADEMIC_TERM_BY_ID: (id) => `/academic-terms/${id}`,
  ACADEMIC_TERM_ACTIVE: '/academic-terms/active',
  ACADEMIC_TERM_CLONE: (id) => `/academic-terms/${id}/clone`,

  CONSTRAINT_DEFINITIONS: '/constraint-definitions',
  CONSTRAINT_DEFINITION_BY_ID: (id) => `/constraint-definitions/${id}`,

  CONSTRAINT_INSTANCES: '/constraint-instances',
  CONSTRAINT_INSTANCE_BY_ID: (id) => `/constraint-instances/${id}`,
  CONSTRAINT_INSTANCE_TOGGLE: (id) => `/constraint-instances/${id}/toggle`,

  EXAMS: '/exams',
  EXAM_BY_ID: (id) => `/exams/${id}`,
  EXAM_SESSIONS: '/exams/sessions',
  EXAM_SESSION_BY_ID: (id) => `/exams/sessions/${id}`,
  EXAM_ROOMS: '/exams/rooms',
  EXAM_ROOM_BY_ID: (id) => `/exams/rooms/${id}`,
  EXAM_PROCTORS: '/exams/proctors',
  EXAM_PROCTOR_BY_ID: (id) => `/exams/proctors/${id}`,
  EXAM_PROCTORS_ME: '/exams/proctors/me',
  EXAM_SCHEDULE_PREFLIGHT: '/exams/schedule/preflight',
  EXAM_SCHEDULE_SOLVE: '/exams/schedule/solve',
  EXAM_SCHEDULE_SCENARIOS: '/exams/schedule/scenarios',
  EXAM_SCHEDULE_FULL: '/exams/schedule/full',
  EXAM_SCHEDULE_EXPORT_PDF: '/exams/schedule/export/pdf',
  EXAM_SCHEDULE_EXPORT_EXCEL: '/exams/schedule/export/excel',
  EXAM_SCHEDULE_MOVE_SESSION: '/exams/schedule/move-session',
  EXAM_SCHEDULE_BY_GROUP: (groupId) => `/exams/schedule/by-group/${groupId}`,
  EXAM_SCHEDULE_BY_DEPARTMENT: (deptId) => `/exams/schedule/by-department/${deptId}`,
  EXAM_SCHEDULE_BY_INSTRUCTOR: (id) => `/exams/schedule/by-instructor/${id}`,
  EXAM_SCHEDULE_BY_ROOM: (roomId) => `/exams/schedule/by-room/${roomId}`,
  EXAM_SCHEDULE_ASSIGN_PROCTORS: (scenarioId) => `/exams/schedule/assign-proctors/${scenarioId}`,

  NOTIFICATIONS: '/notifications',
  NOTIFICATIONS_UNREAD: '/notifications/unread',
  NOTIFICATION_READ: (id) => `/notifications/${id}/read`,
  NOTIFICATIONS_READ_ALL: '/notifications/read-all',
  NOTIFICATION_BY_ID: (id) => `/notifications/${id}`,

  SCHEDULE_SCENARIOS: '/schedule-scenarios',
  SCHEDULE_SCENARIO_BY_ID: (id) => `/schedule-scenarios/${id}`,
  SCHEDULE_SCENARIO_APPROVE: (id) => `/schedule-scenarios/${id}/approve`,
  SCHEDULE_SCENARIO_REJECT: (id) => `/schedule-scenarios/${id}/reject`,
};

export default ENDPOINTS;
