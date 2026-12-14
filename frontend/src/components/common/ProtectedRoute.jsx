import { Navigate, Outlet } from 'react-router-dom';
import { useAuth } from '../../context/AuthContext';

export default function ProtectedRoute({ roles }) {
  const { isAuthenticated, user, loading } = useAuth();

  if (loading) return null;

  if (!isAuthenticated) return <Navigate to="/login" replace />;

  // Sweep #12 — Student rolü sadece kendi schedule sayfasını görebilir.
  // Diğer her route'a girerse '/student/schedule'a yönlenir (Dashboard, sidebar erişimi yok).
  if (user?.role === 'Student' && (!roles || !roles.includes('Student'))) {
    return <Navigate to="/student/schedule" replace />;
  }

  if (roles && roles.length > 0 && !roles.includes(user?.role)) {
    return <Navigate to="/" replace />;
  }

  return <Outlet />;
}
