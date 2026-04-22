import { useNavigate } from 'react-router-dom'
import { useTranslation } from 'react-i18next'

type Props = {
  activeGameGuid: string
}

export function ActiveGameConflict({ activeGameGuid }: Props) {
  const { t } = useTranslation()
  const navigate = useNavigate()

  return (
    <div className="flex flex-col items-center gap-4 rounded-lg border border-amber-200 bg-amber-50 p-6 text-center dark:border-amber-800 dark:bg-amber-950">
      <p className="text-lg font-semibold text-amber-800 dark:text-amber-200">
        {t('game.activeGameConflict')}
      </p>
      <button
        type="button"
        onClick={() => navigate(`/play/room/${activeGameGuid}`)}
        disabled={!activeGameGuid}
        className="rounded-md bg-indigo-600 px-6 py-2 font-semibold text-white transition hover:bg-indigo-500 disabled:cursor-not-allowed disabled:opacity-60 focus:outline-none focus:ring-2 focus:ring-indigo-500 focus:ring-offset-2"
      >
        {t('common.resume')}
      </button>
    </div>
  )
}
