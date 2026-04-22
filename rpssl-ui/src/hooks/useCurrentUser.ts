import { jwtDecode } from 'jwt-decode'
import { useAuth } from 'react-oidc-context'
import { ENV } from '../env'

export type CurrentUser = {
  username: string
  email?: string
  fullName?: string
  roles: string[]
}

type AccessTokenClaims = {
  realm_access?: { roles?: string[] }
  resource_access?: Record<string, { roles?: string[] }>
}

function safeDecode(token: string | undefined): AccessTokenClaims | null {
  if (!token) return null
  try {
    return jwtDecode<AccessTokenClaims>(token)
  } catch {
    return null
  }
}

/**
 * Convenience wrapper around `useAuth` that exposes the most common
 * auth-related values used throughout the app.
 */
export function useCurrentUser() {
  const auth = useAuth()

  const idProfile = auth.user?.profile
  const accessClaims = safeDecode(auth.user?.access_token)

  const realmRoles = accessClaims?.realm_access?.roles ?? []
  const clientRoles = Object.values(accessClaims?.resource_access ?? {})
    .flatMap((entry) => entry.roles ?? [])

  const user: CurrentUser | null = auth.isAuthenticated && idProfile
    ? {
        username:
          (idProfile.preferred_username as string | undefined) ??
          (idProfile.sub as string),
        email: idProfile.email as string | undefined,
        fullName: idProfile.name as string | undefined,
        roles: [...new Set([...realmRoles, ...clientRoles])],
      }
    : null

  return {
    user,
    isAuthenticated: auth.isAuthenticated,
    isLoading: auth.isLoading,
    error: auth.error,
    accessToken: auth.user?.access_token,
    login: () => auth.signinRedirect(),
    register: () => auth.signinRedirect({ prompt: 'create' }),
    logout: async () => {
      await auth.removeUser()
      const url = new URL(`${ENV.OIDC_AUTHORITY}/protocol/openid-connect/logout`)
      url.searchParams.set('client_id', ENV.OIDC_CLIENT_ID)
      url.searchParams.set('post_logout_redirect_uri', ENV.OIDC_POST_LOGOUT_REDIRECT_URI)
      window.location.href = url.toString()
    },
  }
}
