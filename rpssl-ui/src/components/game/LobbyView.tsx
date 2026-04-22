import { useTranslation } from 'react-i18next'
import type { RoomState } from '../../game/roomReducer'
import { useCountdown } from '../../hooks/useCountdown'
import ParticipantList from './ParticipantList'
import LobbyShare from './LobbyShare'

type Props = {
  state: RoomState
  myPlayerGuid: string
  onLeave: () => void
}

function formatCountdown(secondsLeft: number): string {
  const d = Math.floor(secondsLeft / 86400)
  const h = Math.floor((secondsLeft % 86400) / 3600)
  const m = Math.floor((secondsLeft % 3600) / 60)
  const s = secondsLeft % 60
  const parts: string[] = []
  if (d > 0) parts.push(`${d}d`)
  if (h > 0) parts.push(`${h}h`)
  if (m > 0) parts.push(`${m}m`)
  parts.push(`${s}s`)
  return parts.join(' ')
}

export default function LobbyView({ state, myPlayerGuid, onLeave }: Props) {
  const { t } = useTranslation()
  const { secondsLeft } = useCountdown(state.lobbyDeadlineUtc)
  const isInitiator = state.participants[0]?.playerGuid === myPlayerGuid

  return (
    <div className="flex flex-col gap-6">
      <h1 className="text-2xl font-bold">
        {t('game.waitingForPlayers', {
          n: state.participants.length,
          m: state.expectedPlayers,
        })}
      </h1>

      <ParticipantList
        participants={state.participants}
        expectedPlayers={state.expectedPlayers}
      />

      {state.lobbyDeadlineUtc && (
        <p className="text-sm text-slate-600 dark:text-slate-400">
          {t('lobby.lobbyDeadline')}: {formatCountdown(secondsLeft)}
        </p>
      )}

      {isInitiator && state.joinToken && <LobbyShare joinToken={state.joinToken} />}

      <button
        type="button"
        onClick={() => void onLeave()}
        className="w-full rounded-md bg-slate-200 px-4 py-2 font-semibold text-slate-800 transition hover:bg-slate-300 dark:bg-slate-700 dark:text-slate-200 dark:hover:bg-slate-600 sm:w-auto"
      >
        {t('game.leaveLobby')}
      </button>
    </div>
  )
}
