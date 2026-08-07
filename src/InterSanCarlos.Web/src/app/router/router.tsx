import { createBrowserRouter, Navigate } from 'react-router-dom'
import { AnonymousOnlyGuard } from '@/app/guards/AnonymousOnlyGuard'
import { AuthenticatedGuard } from '@/app/guards/AuthenticatedGuard'
import { PermissionGuard } from '@/app/guards/PermissionGuard'
import { AuthLayout } from '@/app/layouts/AuthLayout'
import { SecurityLayout } from '@/app/layouts/SecurityLayout'
import { AccessDeniedPage } from '@/features/authentication/pages/AccessDeniedPage'
import { AuthErrorPage } from '@/features/authentication/pages/AuthErrorPage'
import { ExternalCallbackPage } from '@/features/authentication/pages/ExternalCallbackPage'
import { ForgotPasswordPage } from '@/features/authentication/pages/ForgotPasswordPage'
import { LinkedProvidersPage } from '@/features/authentication/pages/LinkedProvidersPage'
import { LoginPage } from '@/features/authentication/pages/LoginPage'
import { MfaSettingsPage } from '@/features/authentication/pages/MfaSettingsPage'
import { ResetPasswordPage } from '@/features/authentication/pages/ResetPasswordPage'
import { SecurityOverviewPage } from '@/features/authentication/pages/SecurityOverviewPage'
import { SessionsPage } from '@/features/authentication/pages/SessionsPage'
import { AdministrationPage } from '@/features/administration/pages/AdministrationPage'
import { CompleteProfilePage } from '@/features/registration/pages/CompleteProfilePage'
import { RegisterPage } from '@/features/registration/pages/RegisterPage'

export const router = createBrowserRouter([
  {
    element: <AuthLayout />,
    children: [
      {
        path: '/',
        element: <Navigate to="/login" replace />,
      },
      {
        path: '/login',
        element: (
          <AnonymousOnlyGuard>
            <LoginPage />
          </AnonymousOnlyGuard>
        ),
      },
      {
        path: '/registro',
        element: (
          <AnonymousOnlyGuard>
            <RegisterPage />
          </AnonymousOnlyGuard>
        ),
      },
      {
        path: '/registro/completar-perfil',
        element: (
          <AuthenticatedGuard>
            <CompleteProfilePage />
          </AuthenticatedGuard>
        ),
      },
      {
        path: '/recuperar',
        element: <ForgotPasswordPage />,
      },
      {
        path: '/recuperar/restablecer',
        element: <ResetPasswordPage />,
      },
      {
        path: '/auth/callback',
        element: <ExternalCallbackPage />,
      },
      {
        path: '/auth/error',
        element: <AuthErrorPage />,
      },
      {
        path: '/acceso-denegado',
        element: <AccessDeniedPage />,
      },
    ],
  },
  {
    path: '/seguridad',
    element: (
      <AuthenticatedGuard>
        <SecurityLayout />
      </AuthenticatedGuard>
    ),
    children: [
      {
        index: true,
        element: <SecurityOverviewPage />,
      },
      {
        path: 'proveedores',
        element: <LinkedProvidersPage />,
      },
      {
        path: 'sesiones',
        element: <SessionsPage />,
      },
      {
        path: 'mfa',
        element: <MfaSettingsPage />,
      },
      {
        path: 'administracion',
        element: (
          <PermissionGuard permission="users.view">
            <AdministrationPage />
          </PermissionGuard>
        ),
      },
    ],
  },
])
