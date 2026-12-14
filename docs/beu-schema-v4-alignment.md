# BEU Schema v4 Alignment Checklist

## Target tables in scope
- Hierarchy: `university`, `faculty`, `department`, `program`, `curriculum`
- Resources: `instructor`, `instructor_unavailability`, `instructor_preference`, `room`, `room_feature`, `student_group`, `timeslot`
- Course management: `course`, `course_equivalence`, `course_department`, `offering`, `offering_session`, `offering_group`, `offering_instructor`
- Constraint engine: `constraint_definition`, `constraint_instance`, `constraint_param`
- Planning: `academic_term`, `schedule_scenario`, `schedule_assignment`, `assignment_violation`
- Exam: `exam`, `exam_session`, `exam_room`, `exam_proctor`
- Security and notification: `user`, `role`, `user_role`, `notification`

## Implemented in codebase
- EF model includes all target tables above.
- Identity tables are mapped to `user`, `role`, `user_role` and related identity support tables.
- Existing legacy entities are kept on `*_legacy` tables where current application code still depends on them.
- Seed flow creates:
  - university + faculty + 4 departments
  - one undergraduate program and active curriculum per department
  - active academic term + legacy semester
  - time slots
  - default rooms, instructors, groups, courses
  - offerings, offering sessions, offering instructors, offering groups
  - default constraint definitions
  - default users and roles

## Generated migrations
- `20260319113227_BeuSchemaBaseline.cs`

## API layer — completed (2026-03-20)
The following service interfaces, service implementations, DTOs, and API controllers were added:

| Module               | Service Interface             | Controller                        | Route                        |
|----------------------|-------------------------------|-----------------------------------|------------------------------|
| University           | IUniversityService            | UniversitiesController            | /api/universities            |
| Faculty              | IFacultyService               | FacultiesController               | /api/faculties               |
| Program              | IProgramService               | ProgramsController                | /api/programs                |
| Curriculum           | ICurriculumService            | CurriculaController               | /api/curricula               |
| AcademicTerm         | IAcademicTermService          | AcademicTermsController           | /api/academic-terms          |
| ConstraintDefinition | IConstraintDefinitionService  | ConstraintDefinitionsController   | /api/constraint-definitions  |
| ConstraintInstance   | IConstraintInstanceService    | ConstraintInstancesController     | /api/constraint-instances    |
| CourseDepartment     | ICourseDepartmentService      | CourseDepartmentsController       | /api/course-departments      |
| CourseEquivalence    | ICourseEquivalenceService     | CourseEquivalencesController      | /api/course-equivalences     |
| Exam (+ Session/Room/Proctor) | IExamService         | ExamsController                   | /api/exams                   |
| Notification         | INotificationService          | NotificationsController           | /api/notifications           |
| ScheduleScenario     | IScheduleScenarioService      | ScheduleScenariosController       | /api/schedule-scenarios      |

All twelve services registered in `Program.cs`.

## Frontend layer — completed (2026-03-20)
New API client files:
- `src/api/universitiesApi.js`
- `src/api/facultiesApi.js`
- `src/api/programsApi.js`
- `src/api/curriculaApi.js`
- `src/api/academicTermsApi.js`
- `src/api/constraintDefinitionsApi.js`
- `src/api/constraintInstancesApi.js`
- `src/api/courseRelationshipsApi.js`
- `src/api/examsApi.js`
- `src/api/notificationsApi.js`
- `src/api/scheduleScenariosApi.js`

All endpoints added to `src/api/endpoints.js`.

BEU skeleton pages converted to functional screens:
- UniversitiesPage (EntityCrudPage)
- FacultiesPage (EntityCrudPage)
- ProgramsPage (EntityCrudPage)
- CurriculaPage (EntityCrudPage)
- AcademicTermsPage (EntityCrudPage)
- ConstraintDefinitionsPage (EntityCrudPage — new file, admin-only)
- ConstraintInstancesPage (EntityCrudPage)
- ScheduleScenariosPage (EntityCrudPage)
- ExamsPage (EntityCrudPage)
- NotificationsPage (custom — unread/mark-read/delete flow)
- CourseRelationshipsPage (custom two-tab — course_department + course_equivalence)

## Remaining functional alignment work
- service layer migration from legacy `Semester/Schedule/Violation/Constraint` flows to `AcademicTerm/ScheduleScenario/ScheduleAssignment/AssignmentViolation/ConstraintDefinition`
- import/export update to target-schema column names
