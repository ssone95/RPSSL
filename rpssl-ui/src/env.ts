export const ENV = {
  OIDC_AUTHORITY: import.meta.env.VITE_OIDC_AUTHORITY,
  OIDC_CLIENT_ID: import.meta.env.VITE_OIDC_CLIENT_ID,
  OIDC_REDIRECT_URI: import.meta.env.VITE_OIDC_REDIRECT_URI || `${window.location.origin}/`,
  OIDC_POST_LOGOUT_REDIRECT_URI:
    import.meta.env.VITE_OIDC_POST_LOGOUT_REDIRECT_URI || `${window.location.origin}/`,
  OIDC_SCOPE: import.meta.env.VITE_OIDC_SCOPE || 'openid profile email',
  API_BASE_URL: import.meta.env.VITE_API_BASE_URL || 'http://localhost:5144',
} as const
