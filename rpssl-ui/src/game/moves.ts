export type MoveId = 'Rock' | 'Paper' | 'Scissors' | 'Lizard' | 'Spock'

export type Move = {
  id: MoveId
  label: string
  emoji: string
}

export const MOVES: Move[] = [
  { id: 'Rock', label: 'Rock', emoji: '🪨' },
  { id: 'Paper', label: 'Paper', emoji: '📄' },
  { id: 'Scissors', label: 'Scissors', emoji: '✂️' },
  { id: 'Lizard', label: 'Lizard', emoji: '🦎' },
  { id: 'Spock', label: 'Spock', emoji: '🖖' },
]

export type RoundOutcome = 'win' | 'lose' | 'draw'

export type RoundResult = {
  player: MoveId
  opponent: MoveId
  outcome: RoundOutcome
}

const BEATS: Record<MoveId, MoveId[]> = {
  Rock: ['Scissors', 'Lizard'],
  Paper: ['Rock', 'Spock'],
  Scissors: ['Paper', 'Lizard'],
  Lizard: ['Paper', 'Spock'],
  Spock: ['Rock', 'Scissors'],
}

export function resolveRound(player: MoveId, opponent: MoveId): RoundOutcome {
  if (player === opponent) return 'draw'
  return BEATS[player].includes(opponent) ? 'win' : 'lose'
}

export function randomMove(): MoveId {
  const ids = MOVES.map((m) => m.id)
  return ids[Math.floor(Math.random() * ids.length)]
}
