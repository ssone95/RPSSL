import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
  type ReactNode,
} from 'react'
import { useNavigate } from 'react-router-dom'
import { useAuth } from 'react-oidc-context'
import { getMe } from '../api/v2/users'
import { ensureProfile } from '../api/v2/players'
import { setAccessTokenProvider, setTokenExpiredCallback } from '../api/v2/http'
import type { MeDto } from '../api/v2/types'

type MeContextValue = {
  me: MeDto | null
  meReady: boolean
  refresh: () => Promise<void>
  hasRole: (role: 'rpsls-user' | 'rpsls-admin') => boolean
}

const MeContext = createContext<MeContextValue | null>(null)

// eslint-disable-next-line react-refresh/only-export-components
export function useMeContext(): MeContextValue {
  const ctx = useContext(MeContext)
  if (!ctx) throw new Error('useMeContext must be used inside <MeProvider>')
  return ctx
}

type AccessTokenClaims = {
  realm_access?: { roles?: string[] }
}

function decodeToken(token: string | undefined): AccessTokenClaims | null {
  if (!token) return null
  try {
    const parts = token.split('.')
    if (parts.length < 2) return null
    const payload = atob(parts[1].replace(/-/g, '+').replace(/_/g, '/'))
    return JSON.parse(payload) as AccessTokenClaims
  } catch {
    return null
  }
}

export function MeProvider({ children }: { children: ReactNode }) {
  const auth = useAuth()
  const navigate = useNavigate()
  const [me, setMe] = useState<MeDto | null>(null)
  const [meReady, setMeReady] = useState(false)

  useEffect(() => {
    setAccessTokenProvider(() => auth.user?.access_token)
    setTokenExpiredCallback(() => navigate('/login', { replace: true }))
  }, [auth.user?.access_token, navigate])

  const fetchMe = useCallback(async () => {
    try {
      const data = await getMe()
      if (data.player === null) {
        await ensureProfile();
        const updated = await getMe()
        setMe(updated)
      } else {
        setMe(data)
      }
    } catch {
      // silently ignore — e.g. user_banned handled by ErrorBoundary
    } finally {
      setMeReady(true)
    }
  }, [])

  useEffect(() => {
    if (auth.isAuthenticated) {
      // eslint-disable-next-line react-hooks/set-state-in-effect
      void fetchMe()
    } else {
      setMe(null)
      setMeReady(false)
    }
  }, [auth.isAuthenticated, fetchMe])

  const refresh = useCallback(async () => {
    const data = await getMe()
    setMe(data)
  }, [])

  const hasRole = useCallback(
    (role: 'rpsls-user' | 'rpsls-admin') => {
      const claims = decodeToken(auth.user?.access_token)
      return (claims?.realm_access?.roles ?? []).includes(role)
    },
    [auth.user?.access_token],
  )

  const value = useMemo(() => ({ me, meReady, refresh, hasRole }), [me, meReady, refresh, hasRole])

  return <MeContext.Provider value={value}>{children}</MeContext.Provider>
}
