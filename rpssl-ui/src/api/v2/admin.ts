import { apiFetch } from './http'

export function banUser(userGuid: string, reason: string): Promise<void> {
  return apiFetch<void>(`/v2/admin/users/${userGuid}/ban`, {
    method: 'POST',
    body: JSON.stringify({ reason }),
  })
}

export function unbanUser(userGuid: string): Promise<void> {
  return apiFetch<void>(`/v2/admin/users/${userGuid}/unban`, { method: 'POST' })
}

export function suspendPlayer(playerGuid: string, until: string, reason: string): Promise<void> {
  return apiFetch<void>(`/v2/admin/players/${playerGuid}/suspend`, {
    method: 'POST',
    body: JSON.stringify({ suspendedUntil: until, reason }),
  })
}

export function unsuspendPlayer(playerGuid: string): Promise<void> {
  return apiFetch<void>(`/v2/admin/players/${playerGuid}/unsuspend`, { method: 'POST' })
}
