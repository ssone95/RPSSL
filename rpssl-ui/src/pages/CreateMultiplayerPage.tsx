import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { startMultiplayer } from '../api/v2/games'
import { useCreateGame } from '../hooks/useCreateGame'
import { ActiveGameConflict } from '../components/game/ActiveGameConflict'

const MIN_PLAYERS = 3
const MAX_PLAYERS = 9

export default function CreateMultiplayerPage() {
  const { t } = useTranslation()
  const [expectedPlayers, setExpectedPlayers] = useState(MIN_PLAYERS)
  const { trigger, status, activeGameGuid } = useCreateGame(() =>
    startMultiplayer(expectedPlayers).then((r) => ({ gameGuid: r.gameGuid })),
  )

  if (status === 'conflict') {
    return (
      <main className="container mx-auto p-4">
        <ActiveGameConflict activeGameGuid={activeGameGuid!} />
      </main>
    )
  }

  return (
    <main className="container mx-auto p-4" data-testid="create-multiplayer-page">
      <h1 className="mb-6 text-2xl font-bold">{t('nav.playMultiplayer')}</h1>

      <div className="mb-6 flex flex-col gap-2">
        <label className="text-sm font-medium text-slate-700 dark:text-slate-300">
          {t('game.playerCount')}
        </label>
        <div className="flex items-center gap-3">
          <button
            type="button"
            aria-label="-"
            onClick={() => setExpectedPlayers((n) => Math.max(MIN_PLAYERS, n - 1))}
            disabled={expectedPlayers <= MIN_PLAYERS}
            className="flex h-9 w-9 items-center justify-center rounded-md border border-slate-300 text-slate-700 transition hover:bg-slate-100 disabled:cursor-not-allowed disabled:opacity-40 dark:border-slate-600 dark:text-slate-300 dark:hover:bg-slate-800"
          >
            −
          </button>
          <span className="w-6 text-center text-lg font-semibold">{expectedPlayers}</span>
          <button
            type="button"
            aria-label="+"
            onClick={() => setExpectedPlayers((n) => Math.min(MAX_PLAYERS, n + 1))}
            disabled={expectedPlayers >= MAX_PLAYERS}
            className="flex h-9 w-9 items-center justify-center rounded-md border border-slate-300 text-slate-700 transition hover:bg-slate-100 disabled:cursor-not-allowed disabled:opacity-40 dark:border-slate-600 dark:text-slate-300 dark:hover:bg-slate-800"
          >
            +
          </button>
        </div>
      </div>

      <button
        type="button"
        onClick={() => void trigger()}
        disabled={status === 'creating'}
        className="rounded-md bg-indigo-600 px-6 py-2 font-semibold text-white transition hover:bg-indigo-500 disabled:cursor-not-allowed disabled:opacity-60 focus:outline-none focus:ring-2 focus:ring-indigo-500 focus:ring-offset-2"
      >
        {status === 'creating' ? t('game.creating') : t('game.createGame')}
      </button>
    </main>
  )
}
