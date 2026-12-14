import { render, screen } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import ProtectedRoute from './ProtectedRoute';

const useAuthMock = vi.fn();

vi.mock('../../context/AuthContext', () => ({
  useAuth: () => useAuthMock(),
}));

function renderRoute(roles) {
  return render(
    <MemoryRouter initialEntries={['/secure']}>
      <Routes>
        <Route path="/login" element={<div>Login Page</div>} />
        <Route element={<ProtectedRoute roles={roles} />}>
          <Route path="/secure" element={<div>Secure Page</div>} />
        </Route>
        <Route path="/" element={<div>Home Page</div>} />
      </Routes>
    </MemoryRouter>
  );
}

describe('ProtectedRoute', () => {
  it('redirects unauthenticated users to login', () => {
    useAuthMock.mockReturnValue({ isAuthenticated: false, user: null, loading: false });

    renderRoute();

    expect(screen.getByText('Login Page')).toBeInTheDocument();
  });

  it('renders protected content for allowed roles', () => {
    useAuthMock.mockReturnValue({
      isAuthenticated: true,
      user: { role: 'Admin' },
      loading: false,
    });

    renderRoute(['Admin']);

    expect(screen.getByText('Secure Page')).toBeInTheDocument();
  });
});
