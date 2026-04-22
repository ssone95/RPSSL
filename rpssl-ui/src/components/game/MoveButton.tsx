import { useTranslation } from 'react-i18next'
import type { Move } from '../../api/v2/types'
import { MOVES } from '../../game/moves'

const EMOJI_MAP: Record<Move, string> = {
  Rock: '🪨',
  Paper: '📄',
  Scissors: '✂️',
  Lizard: '🦎',
  Spock: '🖖',
}

type Props = {
  move: Move
  onSelect: (m: Move) => void
  disabled: boolean
  selected: boolean
}

export default function MoveButton({ move, onSelect, disabled, selected }: Props) {
  const { t } = useTranslation()
  const moveData = MOVES.find((m) => m.id === move)
  const emoji = moveData ? EMOJI_MAP[move] : ''

  return (
    <button
      type="button"
      onClick={() => onSelect(move)}
      disabled={disabled}
      aria-label={t('game.submitMove', { move })}
      aria-pressed={selected}
      className={`flex flex-col items-center gap-1 rounded-xl border-2 px-4 py-3 text-sm font-semibold transition focus:outline-none focus:ring-2 focus:ring-indigo-500 focus:ring-offset-2 disabled:cursor-not-allowed disabled:opacity-50 ${
        selected
          ? 'border-indigo-500 bg-indigo-50 text-indigo-700 dark:bg-indigo-950 dark:text-indigo-300'
          : 'border-slate-200 bg-white hover:border-indigo-400 hover:bg-indigo-50 dark:border-slate-700 dark:bg-slate-800 dark:hover:border-indigo-500'
      }`}
    >
      <span className="text-2xl" aria-hidden="true">
        {emoji}
      </span>
      <span>{t(`game.move.${move}`)}</span>
    </button>
  )
}
