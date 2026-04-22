import type { GameDto, GameStateDto, LobbyDto, Move } from './types'
import { apiFetch } from './http'

type CreateGameResponse = { gameGuid: string; mode: string; status: string; totalRounds: number; joinToken: string | null; lobbyDeadline: string | null; startedAt: string | null }

export function startPve(): Promise<CreateGameResponse> {
  return apiFetch<CreateGameResponse>('/v2/Games/pve', { method: 'POST' })
}

export function startPvp(): Promise<LobbyDto> {
  return apiFetch<LobbyDto>('/v2/Games/pvp', { method: 'POST' })
}

export function startMultiplayer(expectedPlayers: number): Promise<LobbyDto> {
  return apiFetch<LobbyDto>('/v2/Games/multiplayer', {
    method: 'POST',
    body: JSON.stringify({ expectedPlayers }),
  })
}

export function joinByToken(joinToken: string): Promise<Pick<GameDto, 'gameGuid'>> {
  return apiFetch<Pick<GameDto, 'gameGuid'>>(`/v2/Games/join/${joinToken}`, { method: 'POST' })
}

export function leave(gameGuid: string): Promise<void> {
  return apiFetch<void>(`/v2/Games/${gameGuid}/leave`, { method: 'POST' })
}

export function submitMove(gameGuid: string, roundNumber: number, move: Move): Promise<void> {
  return apiFetch<void>(`/v2/Games/${gameGuid}/rounds/${roundNumber}/move`, {
    method: 'POST',
    body: JSON.stringify({ move }),
  })
}

export function getState(gameGuid: string): Promise<GameStateDto> {
  return apiFetch<GameStateDto>(`/v2/Games/${gameGuid}/state`)
}
