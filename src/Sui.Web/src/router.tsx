import { createBrowserRouter, Navigate, Outlet, useLocation, useSearchParams } from 'react-router';
import { useAuth } from './auth/AuthProvider';
import { LoadingScreen } from './components/LoadingScreen';
import { safeReturnPath } from './lib/format';
import { ClaimPage } from './pages/ClaimPage';
import { DashboardPage } from './pages/DashboardPage';
import { LoginPage } from './pages/LoginPage';
import { NotFoundPage } from './pages/NotFoundPage';
import { PairFallbackPage } from './pages/PairFallbackPage';
import { RegisterPage } from './pages/RegisterPage';

export const router = createBrowserRouter([
  {
    element: <RequireSession />,
    children: [
      { path: '/', element: <DashboardPage /> },
      { path: '/vincular', element: <ClaimPage /> },
    ],
  },
  {
    element: <GuestOnly />,
    children: [
      { path: '/login', element: <LoginPage /> },
      { path: '/registro', element: <RegisterPage /> },
    ],
  },
  { path: '/emparejar', element: <PairFallbackPage /> },
  { path: '*', element: <NotFoundPage /> },
]);

/** Sin sesión, manda al login y recuerda a dónde volver. */
function RequireSession() {
  const { status } = useAuth();
  const location = useLocation();

  if (status === 'loading') {
    return <LoadingScreen />;
  }

  if (status === 'anonymous') {
    const returnTo = encodeURIComponent(location.pathname + location.search);
    return <Navigate to={`/login?volver=${returnTo}`} replace />;
  }

  return <Outlet />;
}

/** Con sesión, /login y /registro llevan al dashboard (o a la ruta pendiente). */
function GuestOnly() {
  const { status } = useAuth();
  const [params] = useSearchParams();

  if (status === 'loading') {
    return <LoadingScreen />;
  }

  if (status === 'authenticated') {
    return <Navigate to={safeReturnPath(params.get('volver'))} replace />;
  }

  return <Outlet />;
}
