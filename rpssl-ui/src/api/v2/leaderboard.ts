import type { GameMode, LeaderboardEntryDto, ScoreboardMatchDto } from './types'
import { apiFetch } from './http'

export function getTop(mode: GameMode, top = 10): Promise<LeaderboardEntryDto[]> {
  return apiFetch<LeaderboardEntryDto[]>(`/v2/Leaderboard/${mode}/${top}`)
}

export function getScoreboard(mode: GameMode): Promise<ScoreboardMatchDto[]> {
  return apiFetch<ScoreboardMatchDto[]>(`/v2/Leaderboard/${mode}/scoreboard`)
}

export function reset(mode: GameMode, reason?: string): Promise<void> {
  return apiFetch<void>('/v2/Leaderboard/reset', {
    method: 'POST',
    body: JSON.stringify({ gameMode: mode, reason }),
  })
}
