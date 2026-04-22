import { useTranslation } from 'react-i18next'
import { startPvp } from '../api/v2/games'
import { useCreateGame } from '../hooks/useCreateGame'
import { ActiveGameConflict } from '../components/game/ActiveGameConflict'

export default function CreatePvpPage() {
  const { t } = useTranslation()
  const { trigger, status, activeGameGuid } = useCreateGame(() =>
    startPvp().then((r) => ({ gameGuid: r.gameGuid })),
  )

  if (status === 'conflict') {
    return (
      <main className="container mx-auto p-4">
        <ActiveGameConflict activeGameGuid={activeGameGuid!} />
      </main>
    )
  }

  return (
    <main className="container mx-auto p-4" data-testid="create-pvp-page">
      <h1 className="mb-6 text-2xl font-bold">{t('nav.playPvp')}</h1>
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
