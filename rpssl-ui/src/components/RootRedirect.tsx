import { Navigate } from 'react-router-dom'
import { useCurrentUser } from '../hooks/useCurrentUser'
import { LoadingScreen } from './LoadingScreen'

export function RootRedirect() {
  const { isLoading, isAuthenticated } = useCurrentUser()
  if (isLoading) return <LoadingScreen />
  return <Navigate to={isAuthenticated ? '/leaderboards' : '/login'} replace />
}
