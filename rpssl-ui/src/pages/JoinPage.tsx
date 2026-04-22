import { useEffect, useRef, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { joinByToken } from '../api/v2/games'
import { getApiErrorCode } from '../api/v2/errors'
import { ConflictError } from '../api/v2/http'
import { useMeContext } from '../contexts/MeContext'
import { ActiveGameConflict } from '../components/game/ActiveGameConflict'
import { LoadingScreen } from '../components/LoadingScreen'
import { useToast } from '../contexts/ToastContext'

type JoinStatus = 'joining' | 'conflict' | 'error'

export default function JoinPage() {
  const { t } = useTranslation()
  const { joinToken } = useParams<{ joinToken: string }>()
  const navigate = useNavigate()
  const { me } = useMeContext()
  const { showToast } = useToast()
  const [joinStatus, setJoinStatus] = useState<JoinStatus>(joinToken ? 'joining' : 'error')
  const [activeGameGuid, setActiveGameGuid] = useState<string | undefined>()
  const didJoin = useRef(false)

  useEffect(() => {
    if (didJoin.current || !joinToken) return
    didJoin.current = true

    joinByToken(joinToken)
      .then((r) => {
        navigate(`/play/room/${r.gameGuid}`, { replace: true })
      })
      .catch((err: unknown) => {
        if (err instanceof ConflictError && err.code === 'active_game_exists') {
          setActiveGameGuid(err.activeGame?.gameGuid ?? me?.activeGame?.gameGuid)
          setJoinStatus('conflict')
        } else {
          const code = getApiErrorCode(err)
          if (code) {
            showToast(t(`errors.${code}`, { defaultValue: t('errors.unknown') }), 'error')
          }
          setJoinStatus('error')
        }
      })
  // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [])

  if (joinStatus === 'joining') {
    return (
      <main className="container mx-auto p-4" data-testid="join-page">
        <LoadingScreen message={t('game.joiningGame')} />
      </main>
    )
  }

  if (joinStatus === 'conflict') {
    return (
      <main className="container mx-auto p-4" data-testid="join-page">
        <ActiveGameConflict activeGameGuid={activeGameGuid ?? me?.activeGame?.gameGuid ?? ''} />
      </main>
    )
  }

  return (
    <main className="container mx-auto p-4" data-testid="join-page">
      <div className="flex flex-col items-center gap-4 py-12 text-center">
        <p className="text-lg font-semibold text-slate-700 dark:text-slate-300">
          {t('game.joinError')}
        </p>
        <Link
          to="/leaderboards"
          className="rounded-md bg-indigo-600 px-6 py-2 font-semibold text-white transition hover:bg-indigo-500"
        >
          {t('game.goHome')}
        </Link>
      </div>
    </main>
  )
}
