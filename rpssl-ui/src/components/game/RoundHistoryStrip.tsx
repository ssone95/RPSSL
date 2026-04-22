import type { RoundResultView } from '../../api/v2/types'
import OutcomeBadge from './OutcomeBadge'

const EMOJI_MAP: Record<string, string> = {
  Rock: '🪨',
  Paper: '📄',
  Scissors: '✂️',
  Lizard: '🦎',
  Spock: '🖖',
}

type Props = {
  history: RoundResultView[]
  myPlayerGuid: string
}

export default function RoundHistoryStrip({ history, myPlayerGuid }: Props) {
  const reversed = [...history].reverse()

  return (
    <div className="flex max-h-48 flex-col gap-1 overflow-y-auto">
      {reversed.map((round) => {
        const myMove = round.moves.find((m) => m.playerGuid === myPlayerGuid)
        return (
          <div
            key={round.roundNumber}
            className="flex flex-wrap items-center gap-2 rounded-md bg-slate-50 px-3 py-2 text-sm dark:bg-slate-800"
          >
            <span className="w-16 font-semibold text-slate-600 dark:text-slate-400">
              #{round.roundNumber}
            </span>
            <div className="flex gap-1">
              {round.moves.map((m) => (
                <span key={m.playerGuid} title={m.displayName ?? m.playerGuid}>
                  {m.move ? (EMOJI_MAP[m.move] ?? m.move) : '—'}
                </span>
              ))}
            </div>
            {myMove && <OutcomeBadge outcome={myMove.roundResult} />}
          </div>
        )
      })}
    </div>
  )
}
