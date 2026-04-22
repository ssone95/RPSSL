import { useMemo } from 'react'
import { useAuth } from 'react-oidc-context'
import { ApiClient } from '../api/client'
import { ENV } from '../env'

const baseUrl = ENV.API_BASE_URL

export function useApi(): ApiClient {
  const auth = useAuth()

  return useMemo(
    () =>
      new ApiClient({
        baseUrl,
        getAccessToken: () => auth.user?.access_token,
      }),
    [auth],
  )
}
