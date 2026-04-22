import { apiFetch } from './http'

export function ensureProfile(): Promise<void> {
  return apiFetch<void>('/v2/Players/me/profile', {
    method: 'GET'
  })
}

export function updateDisplayName(displayName?: string | null): Promise<void> {
  return apiFetch<void>('/v2/Players/me/profile', {
    method: 'PATCH',
    body: JSON.stringify({ displayName: displayName ?? null }),
  })
}

export function deactivateMyProfile(): Promise<void> {
  return apiFetch<void>('/v2/Players/me/deactivate', { method: 'POST' })
}

export function reactivateMyProfile(): Promise<void> {
  return apiFetch<void>('/v2/Players/me/reactivate', { method: 'POST' })
}
