import type {
  AbortReason,
  GameCompletedDto,
  GameMode,
  GameStartedDto,
  GameStateDto,
  GameStatus,
  LobbyStateDto,
  MatchResult,
  Move,
  ParticipantView,
  RoundResultView,
} from '../api/v2/types'

export type RoomState = {
  gameGuid: string
  mode: GameMode
  status: GameStatus
  expectedPlayers: number
  totalRounds: number
  participants: ParticipantView[]
  lobbyDeadlineUtc?: string
  joinToken?: string
  joinUrl?: string
  currentRound?: {
    number: number
    deadlineUtc: string
    mySubmittedMove?: Move
  }
  history: RoundResultView[]
  cumulativeScores: Record<string, number>
  finalOutcome?: {
    perPlayer: Record<string, MatchResult>
    isDraw: boolean
  }
  abort?: {
    reason: AbortReason
    statsImpact: string
  }
  errorCode?: string
  connection: 'connected' | 'reconnecting' | 'disconnected' | 'failed' | 'join_failed'
}

export type RoomAction =
  | { type: 'REHYDRATE'; payload: GameStateDto }
  | { type: 'LOBBY_STATE'; payload: LobbyStateDto }
  | { type: 'GAME_STARTED'; payload: GameStartedDto }
  | { type: 'ROUND_STARTED'; payload: { roundNumber: number; deadlineAt: string } }
  | { type: 'ROUND_RESOLVED'; payload: RoundResultView }
  | { type: 'MOVE_ACKNOWLEDGED'; payload: { roundNumber: number } }
  | { type: 'PARTICIPANT_CONN_CHANGED'; payload: { playerGuid: string; connected: boolean } }
  | { type: 'GAME_COMPLETED'; payload: GameCompletedDto }
  | { type: 'GAME_ABORTED'; payload: { reason: string } }
  | { type: 'CONNECTION_STATUS_CHANGED'; payload: RoomState['connection'] }
  | { type: 'MOVE_SUBMITTED_OPTIMISTIC'; payload: Move }
  | { type: 'MOVE_SUBMIT_FAILED' }
  | { type: 'JOIN_FAILED'; payload?: string }

export const initialRoomState: RoomState = {
  gameGuid: '',
  mode: 'Pve',
  status: 'Pending',
  expectedPlayers: 0,
  totalRounds: 0,
  participants: [],
  history: [],
  cumulativeScores: {},
  connection: 'disconnected',
}

function computeStatsImpact(reason: AbortReason): string {
  switch (reason) {
    case 'LobbyTimeout':
    case 'MassDisconnect':
    case 'PlayerAbandoned':
      return 'loss_recorded'
    case 'HostLeft':
    case 'Admin':
      return 'no_impact'
  }
}

function mapGameStartedToRoomUpdate(dto: GameStartedDto, state: RoomState): RoomState {
  return {
    ...state,
    status: 'Active',
    mode: dto.mode,
    totalRounds: dto.totalRounds,
    participants: dto.participants,
    currentRound: {
      number: dto.firstRound.roundNumber,
      deadlineUtc: dto.firstRound.deadlineAt,
    },
  }
}

function mapGameCompletedToRoomUpdate(dto: GameCompletedDto, state: RoomState): RoomState {
  const newScores = { ...state.cumulativeScores }
  dto.outcomes.forEach((o) => {
    newScores[o.playerGuid] = o.totalScore
  })
  return {
    ...state,
    status: 'Completed',
    cumulativeScores: newScores,
    finalOutcome: {
      perPlayer: Object.fromEntries(dto.outcomes.map((o) => [o.playerGuid, o.result])),
      isDraw: dto.isDraw,
    },
  }
}

function mapGameStateToRoomState(dto: GameStateDto, existing?: RoomState): RoomState {
  const cumulativeScores = Object.fromEntries(
    dto.participants.map((p) => [p.playerGuid, p.totalScore]),
  )

  const finalOutcome =
    dto.status === 'Completed'
      ? {
          perPlayer: Object.fromEntries(
            dto.participants.map((p) => [p.playerGuid, p.matchResult]),
          ),
          isDraw: dto.participants.every((p) => p.matchResult === 'Draw'),
        }
      : undefined

  const existingSubmittedMove =
    existing?.currentRound &&
    dto.currentRound &&
    existing.currentRound.number === dto.currentRound.roundNumber
      ? existing.currentRound.mySubmittedMove
      : undefined

  return {
    gameGuid: dto.gameGuid,
    mode: dto.mode,
    status: dto.status,
    expectedPlayers: dto.expectedPlayers,
    totalRounds: dto.totalRounds,
    participants: dto.participants,
    lobbyDeadlineUtc: dto.lobbyDeadlineUtc ?? undefined,
    joinToken: dto.joinToken ?? undefined,
    joinUrl: dto.joinUrl ?? undefined,
    currentRound: dto.currentRound
      ? {
          number: dto.currentRound.roundNumber,
          deadlineUtc: dto.currentRound.deadlineAt,
          mySubmittedMove: existingSubmittedMove,
        }
      : undefined,
    history: dto.rounds ?? existing?.history ?? [],
    cumulativeScores,
    finalOutcome,
    connection: existing?.connection ?? 'disconnected',
  }
}

export function roomReducer(state: RoomState, action: RoomAction): RoomState {
  switch (action.type) {
    case 'REHYDRATE':
      return mapGameStateToRoomState(action.payload, state)

    case 'LOBBY_STATE':
      return {
        ...state,
        status: 'Pending',
        participants: action.payload.participants,
        expectedPlayers: action.payload.expectedPlayers,
        lobbyDeadlineUtc: action.payload.lobbyDeadline ?? undefined,
      }

    case 'GAME_STARTED':
      return mapGameStartedToRoomUpdate(action.payload, state)

    case 'GAME_COMPLETED':
      return mapGameCompletedToRoomUpdate(action.payload, state)

    case 'ROUND_STARTED':
      return {
        ...state,
        currentRound: {
          number: action.payload.roundNumber,
          deadlineUtc: action.payload.deadlineAt,
        },
      }

    case 'ROUND_RESOLVED': {
      if (state.history.some((r) => r.roundNumber === action.payload.roundNumber)) {
        return state
      }
      const newScores = { ...state.cumulativeScores }
      action.payload.scores.forEach((s) => {
        newScores[s.playerGuid] = s.cumulativeScore
      })
      return {
        ...state,
        history: [...state.history, action.payload],
        cumulativeScores: newScores,
      }
    }

    case 'MOVE_ACKNOWLEDGED':
      return state

    case 'PARTICIPANT_CONN_CHANGED':
      return {
        ...state,
        participants: state.participants.map((p) =>
          p.playerGuid === action.payload.playerGuid
            ? { ...p, isConnected: action.payload.connected }
            : p,
        ),
      }

    case 'GAME_ABORTED': {
      // signalr-interop
      const reason = action.payload.reason as AbortReason
      return {
        ...state,
        status: 'Aborted',
        abort: {
          reason,
          statsImpact: computeStatsImpact(reason),
        },
      }
    }

    case 'JOIN_FAILED':
      return { ...state, connection: 'join_failed', errorCode: action.payload }

    case 'CONNECTION_STATUS_CHANGED':
      return { ...state, connection: action.payload }

    case 'MOVE_SUBMITTED_OPTIMISTIC':
      if (!state.currentRound) return state
      return {
        ...state,
        currentRound: {
          ...state.currentRound,
          mySubmittedMove: action.payload,
        },
      }

    case 'MOVE_SUBMIT_FAILED':
      if (!state.currentRound) return state
      return {
        ...state,
        currentRound: {
          ...state.currentRound,
          mySubmittedMove: undefined,
        },
      }
  }
}
