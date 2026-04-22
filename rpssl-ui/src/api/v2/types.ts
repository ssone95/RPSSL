export type GameMode = 'Pve' | 'Pvp' | 'PvpMultiplayer'
export type Move = 'Rock' | 'Paper' | 'Scissors' | 'Lizard' | 'Spock'
export type MatchResult = 'Win' | 'Loss' | 'Draw' | 'Pending'
export type AbortReason = 'LobbyTimeout' | 'HostLeft' | 'MassDisconnect' | 'Admin' | 'PlayerAbandoned'
export type GameStatus = 'Pending' | 'Active' | 'Completed' | 'Aborted'
export type RoundState = 'WaitingForMoves' | 'Resolving' | 'Resolved'

export type UserDto = {
  userGuid: string
  username: string
  email: string
  isBanned: boolean
}

export type PlayerDto = {
  playerGuid: string
  displayName: string | null
  isSuspended: boolean
  suspendedUntil: string | null
}

export type ActiveGameDto = {
  gameGuid: string
  mode: GameMode
  status: GameStatus
  totalRounds: number
  startedAt: string | null
}

export type MeDto = {
  user: UserDto
  player: PlayerDto | null
  activeGame: ActiveGameDto | null
}

export type GameDto = {
  gameGuid: string
  mode: GameMode
  status: GameStatus
  totalRounds: number
  joinToken: string | null
  lobbyDeadline: string | null
  startedAt: string | null
}

export type LobbyDto = {
  gameGuid: string
  joinToken: string
  joinUrl: string
  lobbyDeadline: string
}

export type ParticipantView = {
  playerGuid: string
  displayName: string | null
  totalScore: number
  roundsWon: number
  roundsLost: number
  roundsDrawn: number
  matchResult: MatchResult
  isConnected: boolean
}

export type RoundStateDto = {
  roundNumber: number
  state: RoundState
  deadlineAt: string
}

export type RoundMoveView = {
  playerGuid: string
  displayName: string | null
  move: Move | null
  roundResult: MatchResult
  pointsEarned: number
}

export type RoundScoreView = {
  playerGuid: string
  cumulativeScore: number
}

export type RoundResultView = {
  roundNumber: number
  isDraw: boolean
  moves: RoundMoveView[]
  scores: RoundScoreView[]
  resolvedAtUtc: string
}

export type GameStateDto = {
  gameGuid: string
  mode: GameMode
  status: GameStatus
  totalRounds: number
  expectedPlayers: number
  joinToken: string | null
  joinUrl: string | null
  lobbyDeadlineUtc: string | null
  currentRound: RoundStateDto | null
  participants: ParticipantView[]
  rounds?: RoundResultView[]
}

export type LobbyStateDto = {
  participants: ParticipantView[]
  expectedPlayers: number
  lobbyDeadline: string | null
}

export type LeaderboardEntryDto = {
  rank: number
  playerGuid: string
  username: string
  displayName: string | null
  totalPoints: number
  totalWins: number
  totalLosses: number
  totalDraws: number
  gamesPlayed: number
}

export type ScoreboardParticipantDto = {
  playerGuid: string
  displayName: string | null
  username: string
  seat: number
  finalScore: number
  result: MatchResult
}

export type ScoreboardMatchDto = {
  gameGuid: string
  mode: GameMode
  completedAt: string
  result: Extract<MatchResult, 'Win' | 'Draw'>
  winnerPlayerGuid: string | null
  participants: ScoreboardParticipantDto[]
}

export type BanRequest = {
  reason: string
}

export type SuspendRequest = {
  suspendedUntil: string
  reason: string
}

export type ResetLeaderboardRequest = {
  gameMode: GameMode
  reason?: string
}

export type CreateMultiplayerRequest = {
  expectedPlayers: number
}

export type SubmitMoveRequest = {
  move: Move
}

export type PlayerOutcomeView = {
  playerGuid: string
  result: MatchResult
  totalScore: number
}

export type GameStartedDto = {
  gameGuid: string
  mode: GameMode
  participants: ParticipantView[]
  totalRounds: number
  firstRound: {
    roundNumber: number
    deadlineAt: string
  }
}

export type GameCompletedDto = {
  outcomes: PlayerOutcomeView[]
  isDraw: boolean
}
