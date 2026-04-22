import type { MeDto } from './types'
import { apiFetch } from './http'

export function getMe(): Promise<MeDto> {
  return apiFetch<MeDto>('/v2/Users/me')
}

export function deactivateMe(): Promise<void> {
  return apiFetch<void>('/v2/Users/me/deactivate', { method: 'POST' })
}

export function reactivateMe(): Promise<void> {
  return apiFetch<void>('/v2/Users/me/reactivate', { method: 'POST' })
}
