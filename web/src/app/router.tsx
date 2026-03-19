import { lazy, useEffect, type ReactNode } from "react";
import {
  createBrowserRouter,
  Navigate,
  RouterProvider,
} from "react-router-dom";
import { useAuthStore } from "@/features/auth";
import { ROUTES } from "@/shared/config/routes";

const LoginPage = lazy(() => import("@/pages/login/ui/LoginPage"));
const RegisterPage = lazy(() => import("@/pages/register/ui/RegisterPage"));
const HomePage = lazy(() => import("@/pages/home/ui/HomePage"));
const FileDetailPage = lazy(() => import("@/pages/file-detail/ui/FileDetailPage"));

function ProtectedRoute({ children }: { children: ReactNode }) {
  const user = useAuthStore((s) => s.user);
  const initialized = useAuthStore((s) => s.initialized);
  if (!initialized) return null;
  if (!user) return <Navigate to={ROUTES.LOGIN} replace />;
  return <>{children}</>;
}

const router = createBrowserRouter([
  {
    path: ROUTES.LOGIN,
    element: <LoginPage />,
  },
  {
    path: ROUTES.REGISTER,
    element: <RegisterPage />,
  },
  {
    path: ROUTES.HOME,
    element: (
      <ProtectedRoute>
        <HomePage />
      </ProtectedRoute>
    ),
  },
  {
    path: ROUTES.FILE_PATTERN,
    element: (
      <ProtectedRoute>
        <FileDetailPage />
      </ProtectedRoute>
    ),
  },
]);

export function AppRouter() {
  const initialize = useAuthStore((s) => s.initialize);

  useEffect(() => {
    void initialize();
  }, [initialize]);

  return <RouterProvider router={router} />;
}
