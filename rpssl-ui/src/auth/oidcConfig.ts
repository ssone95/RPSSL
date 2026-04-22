import { WebStorageStateStore } from 'oidc-client-ts'
import type { AuthProviderProps } from 'react-oidc-context'
import { ENV } from '../env'

const authority = ENV.OIDC_AUTHORITY
const client_id = ENV.OIDC_CLIENT_ID
const redirect_uri = ENV.OIDC_REDIRECT_URI
const post_logout_redirect_uri = ENV.OIDC_POST_LOGOUT_REDIRECT_URI
const scope = ENV.OIDC_SCOPE

export const oidcConfig: AuthProviderProps = {
  authority,
  client_id,
  redirect_uri,
  post_logout_redirect_uri,
  scope,
  response_type: 'code',
  automaticSilentRenew: true,
  loadUserInfo: true,
  // Persist tokens across page reloads so refresh works without re-login.
  userStore: new WebStorageStateStore({ store: window.localStorage }),
  // Strip ?code=&state= from the URL after a successful login redirect.
  onSigninCallback: () => {
    window.history.replaceState({}, document.title, window.location.pathname)
  },
}
