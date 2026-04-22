import { useTranslation } from 'react-i18next'
import type { Move } from '../../api/v2/types'
import { MOVES, randomMove } from '../../game/moves'
import { useCountdown } from '../../hooks/useCountdown'
import MoveButton from './MoveButton'

const CIRCUMFERENCE = 2 * Math.PI * 45
const MAX_SECONDS = 30

type Props = {
  mySubmittedMove?: Move
  deadlineUtc?: string
  participantCount: number
  onSubmit: (move: Move) => void
  disabled: boolean
}

export default function MovePicker({
  mySubmittedMove,
  deadlineUtc,
  participantCount,
  onSubmit,
  disabled,
}: Props) {
  const { t } = useTranslation()
  const { secondsLeft } = useCountdown(deadlineUtc)
  const fraction = Math.min(1, secondsLeft / MAX_SECONDS)
  const dashOffset = CIRCUMFERENCE * (1 - fraction)

  if (disabled) {
    return (
      <div className="flex flex-col items-center gap-3 rounded-xl border border-slate-200 bg-slate-50 p-6 text-center dark:border-slate-700 dark:bg-slate-800">
        <p className="text-lg font-semibold text-slate-700 dark:text-slate-300">
          {t('game.submitted', { move: mySubmittedMove })}
        </p>
        <p className="text-sm text-slate-500 dark:text-slate-400">
          {t('game.waitingForOpponents', { count: participantCount - 1 })}
        </p>
      </div>
    )
  }

  return (
    <div className="flex flex-col items-center gap-4">
      <div className="relative flex items-center justify-center" aria-hidden="true">
        <svg width="100" height="100" viewBox="0 0 100 100" className="-rotate-90">
          <circle cx="50" cy="50" r="45" fill="none" stroke="currentColor" strokeWidth="6"
            className="text-slate-200 dark:text-slate-700"
          />
          <circle
            cx="50"
            cy="50"
            r="45"
            fill="none"
            stroke="currentColor"
            strokeWidth="6"
            strokeDasharray={CIRCUMFERENCE}
            strokeDashoffset={dashOffset}
            strokeLinecap="round"
            className="text-indigo-500 transition-[stroke-dashoffset] duration-500"
          />
        </svg>
        <span className="absolute text-xl font-bold tabular-nums">{secondsLeft}</span>
      </div>

      <span aria-live="polite" className="sr-only">
        {secondsLeft} seconds remaining
      </span>

      <div className="grid w-full grid-cols-2 gap-3 sm:grid-cols-5">
        {MOVES.map((m) => (
          <MoveButton
            key={m.id}
            move={m.id}
            onSelect={onSubmit}
            disabled={disabled}
            selected={mySubmittedMove === m.id}
          />
        ))}
      </div>

      <button
        type="button"
        onClick={() => onSubmit(randomMove())}
        className="w-full rounded-lg border border-slate-300 bg-white px-4 py-2 text-sm font-medium text-slate-700 transition hover:bg-slate-50 dark:border-slate-600 dark:bg-slate-800 dark:text-slate-300 dark:hover:bg-slate-700 sm:w-auto"
      >
        {t('game.randomPick')}
      </button>
    </div>
  )
}
