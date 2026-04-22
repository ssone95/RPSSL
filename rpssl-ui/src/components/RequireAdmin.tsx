import type { ReactNode } from 'react'
import { Navigate } from 'react-router-dom'
import { useMeContext } from '../contexts/MeContext'
import { RequireAuth } from './RequireAuth'

type RequireAdminProps = {
  children: ReactNode
}

export function RequireAdmin({ children }: RequireAdminProps) {
  const { hasRole } = useMeContext()

  if (!hasRole('rpsls-admin')) {
    return <Navigate to="/" replace />
  }

  return <>{children}</>
}

export function RequireAdminRoute({ children }: RequireAdminProps) {
  return (
    <RequireAuth>
      <RequireAdmin>{children}</RequireAdmin>
    </RequireAuth>
  )
}
