import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'
import type { AbortReason } from '../../api/v2/types'
import type { RoomState } from '../../game/roomReducer'

type Props = {
  state: RoomState
}

const ABORT_REASON_KEYS: Record<AbortReason, string> = {
  LobbyTimeout: 'game.abortReason.LobbyTimeout',
  HostLeft: 'game.abortReason.HostLeft',
  MassDisconnect: 'game.abortReason.MassDisconnect',
  Admin: 'game.abortReason.Admin',
  PlayerAbandoned: 'game.abortReason.PlayerAbandoned',
}

export default function AbortedView({ state }: Props) {
  const { t } = useTranslation()
  const reason = state.abort?.reason
  const statsImpact = state.abort?.statsImpact

  const statsKey =
    statsImpact === 'loss_recorded' ? 'game.statsImpact.lossRecorded' : 'game.statsImpact.noImpact'

  return (
    <div className="flex flex-col gap-4">
      <h1 className="text-2xl font-bold">{t('game.gameAborted')}</h1>

      {reason && (
        <p className="text-slate-700 dark:text-slate-300">{t(ABORT_REASON_KEYS[reason])}</p>
      )}

      {statsImpact && (
        <p className="text-sm text-slate-600 dark:text-slate-400">{t(statsKey)}</p>
      )}

      <Link
        to="/"
        className="font-medium text-indigo-600 underline hover:text-indigo-500 dark:text-indigo-400"
      >
        {t('game.goHome')}
      </Link>
    </div>
  )
}
