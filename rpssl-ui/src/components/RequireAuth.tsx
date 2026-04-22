import type { ReactNode } from 'react'
import { Navigate } from 'react-router-dom'
import { useCurrentUser } from '../hooks/useCurrentUser'
import { useMeContext } from '../contexts/MeContext'
import { LoadingScreen } from './LoadingScreen'

type RequireAuthProps = {
  children: ReactNode
}

export function RequireAuth({ children }: RequireAuthProps) {
  const { isAuthenticated, isLoading } = useCurrentUser()
  const { meReady } = useMeContext()

  if (isLoading) return <LoadingScreen />
  if (!isAuthenticated) return <Navigate to="/login" replace />
  if (!meReady) return <LoadingScreen />
  return <>{children}</>
}
