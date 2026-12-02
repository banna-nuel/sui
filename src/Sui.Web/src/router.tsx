import { lazy, Suspense, useEffect } from 'react';
import { createBrowserRouter, Navigate, Outlet, useLocation, useSearchParams } from 'react-router';
import { useAuth } from './auth/AuthProvider';
import { LoadingScreen } from './components/LoadingScreen';
import { safeReturnPath } from './lib/format';

/*
 * Carga por rutas: cada página es un fragmento aparte. Las públicas (Inicio, Seguridad, Ayuda,
 * login, registro) no descargan SignalR ni el generador de QR: esos solo llegan con el panel.
 */
const HomePage = lazy(() => import('./pages/HomePage').then((module) => ({ default: module.HomePage })));
const SecurityPage = lazy(() => import('./pages/SecurityPage').then((module) => ({ default: module.SecurityPage })));
const HelpPage = lazy(() => import('./pages/HelpPage').then((module) => ({ default: module.HelpPage })));
const LoginPage = lazy(() => import('./pages/LoginPage').then((module) => ({ default: module.LoginPage })));
const RegisterPage = lazy(() => import('./pages/RegisterPage').then((module) => ({ default: module.RegisterPage })));
const ClaimPage = lazy(() => import('./pages/ClaimPage').then((module) => ({ default: module.ClaimPage })));
const PairFallbackPage = lazy(() => import('./pages/PairFallbackPage').then((module) => ({ default: module.PairFallbackPage })));
const NotFoundPage = lazy(() => import('./pages/NotFoundPage').then((module) => ({ default: module.NotFoundPage })));
const PanelLayout = lazy(() => import('./panel/PanelLayout').then((module) => ({ default: module.PanelLayout })));
const OverviewPage = lazy(() => import('./panel/OverviewPage').then((module) => ({ default: module.OverviewPage })));
const ActivityPage = lazy(() => import('./panel/ActivityPage').then((module) => ({ default: module.ActivityPage })));

export const router = createBrowserRouter([
  {
    element: <RootLayout />,
    children: [
      { path: '/', element: <HomePage /> },
      { path: '/seguridad', element: <SecurityPage /> },
      { path: '/ayuda', element: <HelpPage /> },
      { path: '/emparejar', element: <PairFallbackPage /> },
      {
        element: <RequireSession />,
        children: [
          { path: '/vincular', element: <ClaimPage /> },
          {
            path: '/panel',
            element: <PanelLayout />,
            children: [
              { index: true, element: <OverviewPage /> },
              { path: 'actividad', element: <ActivityPage /> },
            ],
          },
        ],
      },
      {
        element: <GuestOnly />,
        children: [
          { path: '/login', element: <LoginPage /> },
          { path: '/registro', element: <RegisterPage /> },
        ],
      },
      { path: '*', element: <NotFoundPage /> },
    ],
  },
]);

function RootLayout() {
  return (
    <>
      <ScrollToTop />
      <Suspense fallback={<LoadingScreen />}>
        <Outlet />
      </Suspense>
    </>
  );
}

/** Al cambiar de página se vuelve arriba (salvo enlaces a una sección: /ayuda#vincular). */
function ScrollToTop() {
  const { pathname, hash } = useLocation();

  useEffect(() => {
    if (!hash) {
      window.scrollTo(0, 0);
    }
  }, [pathname, hash]);

  return null;
}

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

/** Con sesión, /login y /registro llevan al panel (o a la ruta pendiente). */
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
