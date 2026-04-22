import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'
import type { RoomState } from '../../game/roomReducer'
import OutcomeBadge from './OutcomeBadge'
import Scoreboard from './Scoreboard'

type Props = {
  state: RoomState
  myPlayerGuid: string
}

export default function CompletedView({ state, myPlayerGuid }: Props) {
  const { t } = useTranslation()

  return (
    <div className="flex flex-col gap-6">
      <h1 className="text-2xl font-bold">{t('game.gameOver')}</h1>

      <Scoreboard
        participants={state.participants}
        scores={state.cumulativeScores}
        myPlayerGuid={myPlayerGuid}
      />

      {state.finalOutcome && (
        <div className="flex flex-col gap-2">
          {state.participants.map((p) => (
            <div key={p.playerGuid} className="flex items-center gap-3">
              <span className="font-medium">{p.displayName ?? p.playerGuid}</span>
              <OutcomeBadge
                outcome={state.finalOutcome!.perPlayer[p.playerGuid] ?? 'Pending'}
              />
            </div>
          ))}
        </div>
      )}

      <Link
        to="/leaderboards"
        className="font-medium text-indigo-600 underline hover:text-indigo-500 dark:text-indigo-400"
      >
        {t('game.viewLeaderboard')}
      </Link>
    </div>
  )
}
