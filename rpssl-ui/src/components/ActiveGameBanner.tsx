import { useTranslation } from 'react-i18next'
import { Link, useLocation } from 'react-router-dom'
import { useMeContext } from '../contexts/MeContext'

export function ActiveGameBanner() {
  const { t } = useTranslation()
  const { me } = useMeContext()
  const location = useLocation()

  if (!me?.activeGame) return null

  const gameGuid = me.activeGame.gameGuid
  const roomPath = `/play/room/${gameGuid}`

  if (location.pathname === roomPath) return null

  return (
    <div className="flex items-center justify-center gap-4 bg-indigo-600 px-6 py-2 text-sm text-white">
      <span>{t('game.resumeGame')}</span>
      <Link
        to={roomPath}
        className="rounded-md bg-white px-3 py-1 text-xs font-semibold text-indigo-600 transition hover:bg-indigo-50"
      >
        {t('common.resume')}
      </Link>
    </div>
  )
}
