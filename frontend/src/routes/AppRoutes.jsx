import { Route, Routes } from 'react-router-dom';
import MainLayout from '../layouts/MainLayout';
import ProtectedRoute from '../components/common/ProtectedRoute';
import LoginPage from '../pages/LoginPage';
import Dashboard from '../pages/Dashboard';
import UniversitiesPage from '../pages/beu/UniversitiesPage';
import FacultiesPage from '../pages/beu/FacultiesPage';
import ProgramsPage from '../pages/beu/ProgramsPage';
import CurriculaPage from '../pages/beu/CurriculaPage';
import AcademicTermsPage from '../pages/beu/AcademicTermsPage';
import CourseRelationshipsPage from '../pages/beu/CourseRelationshipsPage';
import ConstraintInstancesPage from '../pages/beu/ConstraintInstancesPage';
import ScheduleScenariosPage from '../pages/beu/ScheduleScenariosPage';
import ExamsPage from '../pages/beu/ExamsPage';
import NotificationsPage from '../pages/beu/NotificationsPage';
import ConstraintDefinitionsPage from '../pages/beu/ConstraintDefinitionsPage';
import DepartmentsPage from '../pages/data/DepartmentsPage';
import CoursesPage from '../pages/data/CoursesPage';
import InstructorsPage from '../pages/data/InstructorsPage';
import RoomsPage from '../pages/data/RoomsPage';
import StudentGroupsPage from '../pages/data/StudentGroupsPage';
import TimeSlotsPage from '../pages/data/TimeSlotsPage';
import OfferingsPage from '../pages/data/OfferingsPage';
import ConstraintsPolicyPage from '../pages/ConstraintsPolicyPage';
import ScheduleSolvePage from '../pages/ScheduleSolvePage';
import ScheduleViewPage from '../pages/ScheduleViewPage';
import ImportExportPage from '../pages/ImportExportPage';
import ChangePasswordPage from '../pages/ChangePasswordPage';
import ForgotPasswordPage from '../pages/ForgotPasswordPage';
import ResetPasswordPage from '../pages/ResetPasswordPage';
import AuditLogsPage from '../pages/AuditLogsPage';
import ViolationsLogsPage from '../pages/ViolationsLogsPage';
import ReportsPage from '../pages/ReportsPage';
import ExamSchedulePage from '../pages/ExamSchedulePage';
import InstructorPortalPage from '../pages/InstructorPortalPage';
import AssistantPortalPage from '../pages/AssistantPortalPage';
import MyProctoringPage from '../pages/MyProctoringPage';
import StudentSchedulePage from '../pages/StudentSchedulePage';

export default function AppRoutes() {
  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />
      <Route path="/forgot-password" element={<ForgotPasswordPage />} />
      <Route path="/reset-password" element={<ResetPasswordPage />} />

      {/* Sweep #12 — Öğrenci portalı: MainLayout (sidebar+topbar) dışında, kendi minimal layout'u var */}
      <Route element={<ProtectedRoute roles={['Student']} />}>
        <Route path="/student/schedule" element={<StudentSchedulePage />} />
      </Route>

      <Route element={<ProtectedRoute />}>
        <Route element={<MainLayout />}>
          <Route index element={<Dashboard />} />
          <Route element={<ProtectedRoute roles={['Root', 'SuperAdmin']} />}>
            <Route path="/beu/universities" element={<UniversitiesPage />} />
            <Route path="/beu/faculties" element={<FacultiesPage />} />
            <Route path="/beu/programs" element={<ProgramsPage />} />
            <Route path="/beu/curricula" element={<CurriculaPage />} />
            <Route path="/beu/academic-terms" element={<AcademicTermsPage />} />
            <Route path="/beu/constraint-definitions" element={<ConstraintDefinitionsPage />} />
          </Route>

          <Route element={<ProtectedRoute roles={['Root', 'SuperAdmin', 'DepartmentCoordinator']} />}>
            <Route path="/beu/course-relationships" element={<CourseRelationshipsPage />} />
            <Route path="/beu/constraint-instances" element={<ConstraintInstancesPage />} />
            <Route path="/beu/schedule-scenarios" element={<ScheduleScenariosPage />} />
          </Route>

          {/* Model B: Asistan sınav programı & gözetmen atamasına tam yetkili */}
          <Route element={<ProtectedRoute roles={['Root', 'SuperAdmin', 'DepartmentCoordinator', 'Assistant']} />}>
            <Route path="/beu/exams" element={<ExamsPage />} />
            <Route path="/exam-schedule" element={<ExamSchedulePage />} />
          </Route>

          <Route element={<ProtectedRoute roles={['Root', 'SuperAdmin', 'DepartmentCoordinator', 'Instructor', 'Assistant']} />}>
            <Route path="/beu/notifications" element={<NotificationsPage />} />
            <Route path="/change-password" element={<ChangePasswordPage />} />
          </Route>

          <Route element={<ProtectedRoute roles={['Root', 'SuperAdmin', 'DepartmentCoordinator', 'Instructor']} />}>
            <Route path="/data/instructors" element={<InstructorsPage />} />
          </Route>
          <Route element={<ProtectedRoute roles={['Instructor', 'Root', 'SuperAdmin']} />}>
            <Route path="/instructor/portal" element={<InstructorPortalPage />} />
          </Route>
          <Route element={<ProtectedRoute roles={['Assistant', 'Root', 'SuperAdmin']} />}>
            <Route path="/assistant/portal" element={<AssistantPortalPage />} />
            <Route path="/assistant/proctoring" element={<MyProctoringPage />} />
          </Route>
          <Route path="/schedule/view" element={<ScheduleViewPage />} />

          <Route element={<ProtectedRoute roles={['Root', 'SuperAdmin', 'DepartmentCoordinator']} />}>
            <Route path="/data/departments" element={<DepartmentsPage />} />
            <Route path="/data/courses" element={<CoursesPage />} />
            <Route path="/data/rooms" element={<RoomsPage />} />
            <Route path="/data/student-groups" element={<StudentGroupsPage />} />
            <Route path="/data/offerings" element={<OfferingsPage />} />
            <Route path="/constraints" element={<ConstraintsPolicyPage />} />
            <Route path="/schedule/solve" element={<ScheduleSolvePage />} />
            <Route path="/violations" element={<ViolationsLogsPage />} />
            <Route path="/reports" element={<ReportsPage />} />
          </Route>

          <Route element={<ProtectedRoute roles={['Root', 'SuperAdmin']} />}>
            <Route path="/data/time-slots" element={<TimeSlotsPage />} />
            {/* İçe/dışa aktarma admin-only (cross-dept veri sızıntısı koruması, backend RequireAdmin ile hizalı) */}
            <Route path="/import-export" element={<ImportExportPage />} />
            <Route path="/audit-logs" element={<AuditLogsPage />} />
          </Route>
        </Route>
      </Route>
    </Routes>
  );
}
