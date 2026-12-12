import { Navigate, Outlet } from 'react-router'
import { useAuth } from '../auth/useAuth'

// Login and register pages: a logged-in user goes straight to the dashboard
export function PublicOnlyRoute() {
  const { isAuthenticated } = useAuth()
  return isAuthenticated ? <Navigate to="/" replace /> : <Outlet />
}