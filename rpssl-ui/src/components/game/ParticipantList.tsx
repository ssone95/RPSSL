import { useTranslation } from 'react-i18next'
import type { ParticipantView } from '../../api/v2/types'
import ConnectionDot from './ConnectionDot'

type Props = {
  participants: ParticipantView[]
  expectedPlayers: number
}

export default function ParticipantList({ participants, expectedPlayers }: Props) {
  const { t } = useTranslation()
  const emptySlots = Math.max(0, expectedPlayers - participants.length)

  return (
    <ul className="flex flex-col gap-2">
      {participants.map((p, i) => (
        <li
          key={p.playerGuid}
          className="flex items-center gap-3 rounded-lg border border-slate-200 bg-white px-4 py-3 dark:border-slate-700 dark:bg-slate-800"
        >
          <span className="text-xs font-semibold text-slate-500 dark:text-slate-400">
            {t('lobby.seat', { n: i + 1 })}
          </span>
          <span className="flex-1 font-medium">{p.displayName ?? p.playerGuid}</span>
          <ConnectionDot connected={p.isConnected} />
        </li>
      ))}
      {Array.from({ length: emptySlots }).map((_, i) => (
        <li
          key={`empty-${i}`}
          className="flex items-center gap-3 rounded-lg border border-dashed border-slate-300 bg-slate-50 px-4 py-3 dark:border-slate-600 dark:bg-slate-900"
        >
          <span className="text-xs font-semibold text-slate-400 dark:text-slate-500">
            {t('lobby.seat', { n: participants.length + i + 1 })}
          </span>
          <span className="flex-1 text-slate-400 dark:text-slate-500">
            {t('lobby.waitingForPlayer')}
          </span>
        </li>
      ))}
    </ul>
  )
}
