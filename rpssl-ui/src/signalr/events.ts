import type {
  GameCompletedDto,
  GameStartedDto,
  LobbyStateDto,
  RoundResultView,
} from '../api/v2/types'

export type HubEvent =
  | { type: 'LobbyState'; payload: LobbyStateDto }
  | { type: 'GameStarted'; payload: GameStartedDto }
  | { type: 'RoundStarted'; payload: { roundNumber: number; deadlineAt: string; connectedPlayerGuids: string[] } }
  | { type: 'RoundResolved'; payload: RoundResultView }
  | { type: 'MoveAcknowledged'; payload: { roundNumber: number } }
  | { type: 'ParticipantConnectionChanged'; payload: { playerGuid: string; connected: boolean } }
  | { type: 'GameCompleted'; payload: GameCompletedDto }
  | { type: 'GameAborted'; payload: { reason: string } }

export type HubEventMap = {
  LobbyState: LobbyStateDto
  GameStarted: GameStartedDto
  RoundStarted: { roundNumber: number; deadlineAt: string; connectedPlayerGuids: string[] }
  RoundResolved: RoundResultView
  MoveAcknowledged: { roundNumber: number }
  ParticipantConnectionChanged: { playerGuid: string; connected: boolean }
  GameCompleted: GameCompletedDto
  GameAborted: { reason: string }
}

export type UnsubscribeFn = () => void
